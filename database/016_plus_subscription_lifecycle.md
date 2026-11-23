# Plus subscription lifecycle (migration 016)

Migration 016 is **not applied** by this document. All stored `*Utc` values are UTC;
`datetime2` does not carry a timezone offset. The first release has no payment or
admin endpoint. Existing businesses have no subscription row and remain Standard.

| Stored status | Meaning | Plus entitlement |
| --- | --- | --- |
| `pending` | Unconfirmed request; its proposed period is reserved against overlap | Never |
| `scheduled` | Confirmed future period | Yes, only from `StartsAtUtc` through just before `ExpiresAtUtc` |
| `active` | Confirmed current period | Yes, only from `StartsAtUtc` through just before `ExpiresAtUtc` |
| `expired` | Historical period after its end | Never |
| `cancelled` | Emergency cancellation or withdrawal before a period starts | Never |

`CancelAtPeriodEnd = 1` on an `active` or `scheduled` row is normal cancellation.
The row retains entitlement until `ExpiresAtUtc`; no background job is needed to
remove the right at that instant. `CancelledAtUtc` remains null. An emergency
cancellation changes `Status` to `cancelled`, sets `CancelledAtUtc` to the current
UTC instant, clears `CancelAtPeriodEnd`, and removes entitlement immediately.
When a `pending` or `scheduled` period is withdrawn before it starts, it also
becomes `cancelled` with a UTC cancellation timestamp.

The database trigger is the authoritative lifecycle rule. Codes are lowercase
and binary-collated to match `SubscriptionStatusCodes` in C#:

| Existing status | Allowed next status | Conditions |
| --- | --- | --- |
| New row | `pending`, `scheduled`, `active` | `active` must be within its UTC period; terminal rows cannot be inserted |
| `pending` | `pending`, `scheduled`, `active`, `cancelled` | `active` must be within its UTC period |
| `scheduled` | `scheduled`, `active`, `expired`, `cancelled` | `active` must be within its UTC period; `expired` only after expiry |
| `active` | `active`, `expired`, `cancelled` | `expired` only after expiry; cancellation requires a reason and a current UTC timestamp |
| `expired`, `cancelled` | None | Terminal rows cannot be updated, including their cancellation timestamps |

Nonterminal same-status metadata updates are audited. `CancelledAtUtc` is null
until the one transition to `cancelled`; it cannot be changed afterwards. The
timestamp must be no later than the database clock and no more than five minutes
old. For an active period it must fall inside that period. The trigger prevents
changes to business, plan, renewal parent, creation time, or period dates after
creation. Cancellation of any period, or setting or revoking
`CancelAtPeriodEnd`, requires a nonempty audit reason. `UpdatedAtUtc` cannot move
backwards. Extension creates a new row.

## Future admin write transaction

No API or write repository is provided in this phase. A future admin operation
must perform these steps on **one SQL connection and one transaction**:

1. Verify the authenticated user's `ActiveAdmin` authorization, then verify
   `dbo.Users.Role = 'admin' AND IsActive = 1` within the transaction. Do not
   take an actor ID from client input.
2. Use a dedicated, least-privilege Plus write connection. A single central
   write-session initializer must execute the seven filtered-index options on
   that open connection before any DML: `ANSI_NULLS`, `ANSI_PADDING`,
   `ANSI_WARNINGS`, `ARITHABORT`, `CONCAT_NULL_YIELDS_NULL`, and
   `QUOTED_IDENTIFIER` `ON`; `NUMERIC_ROUNDABORT` `OFF`. Fail closed if any
   `SESSIONPROPERTY` check disagrees. Migration-time options do not configure
   later pooled connections. Keep the same connection throughout the operation.
   Set `SESSION_CONTEXT('SubscriptionActorUserId')` to the authenticated admin
   ID and `SESSION_CONTEXT('SubscriptionChangeReason')` to the reviewed reason.
   Clear both before returning the pooled connection.
3. Acquire `sp_getapplock` with `Exclusive`, `Transaction` ownership, and resource
   `plus-subscription-business:<BusinessId>` **before** reading or changing
   subscription rows. Check its return code and retry transient deadlocks only
   after rolling back. Multi-business work locks IDs in ascending order.
4. For renewal, read the latest confirmed/reserved period while holding the
   lock. Create the new row as `pending`, then confirm it as `scheduled` only
   after the future business/payment checks. Set `RenewalOfSubscriptionId` to
   its predecessor and `StartsAtUtc` exactly to that predecessor's
   `ExpiresAtUtc`. Calculate `ExpiresAtUtc` from the new term. The database
   trigger checks parent, business, exact start, and interval overlap.
5. For normal cancellation, withdraw **all** future `pending`, `scheduled`, or
   `active` periods for the business, whether linked by `RenewalOfSubscriptionId`
   or not, in the same transaction. Then set `CancelAtPeriodEnd = 1` on the
   current row. The current period continues through `ExpiresAtUtc`; while it
   remains current, the trigger rejects a later entitlement-capable period.
   A new, separately authorized subscription can be created after that period
   ends. For emergency cancellation, withdraw **all** such future periods first,
   then set
   `Status = 'cancelled'`, `CancelledAtUtc = SYSUTCDATETIME()`, and clear the
   period-end flag. A nonempty reason is required for every cancellation or
   change to the period-end flag. These operations may use one set-based UPDATE for current and
   future rows; the trigger validates the final `inserted` set. Set
   `UpdatedAtUtc = SYSUTCDATETIME()` on changes. Any failure rolls back the
   subscription and audit changes together.
6. The integrity trigger writes `SubscriptionAudit` for every insert/update
   in the same transaction. Commit only after all changes succeed; otherwise
   roll back all rows and audit entries together. Never delete history.

The trigger also obtains the business application lock and rejects overlapping
effective periods for direct SQL writes. Taking the lock **before** writing in
the admin transaction reduces deadlocks. The trigger checks that the named
actor exists as an active admin for audit quality; `SESSION_CONTEXT` is
caller-controlled and is **not** proof of the caller's identity. The future
write path must accept the actor only from the authenticated server principal,
pass the `ActiveAdmin` policy, and recheck `dbo.Users` in the same transaction.
Expose mutation through narrowly scoped stored procedures (or an equivalent
restricted writer principal), grant the application writer `EXECUTE` only, and
do not grant direct INSERT/UPDATE/DELETE on subscription or audit tables.
Protect schema and trigger changes separately. Do not use a `db_owner` login for
the Plus write connection. With the configured Windows-authenticated connection,
the inspected local user maps to `dbo`/`db_owner` on `YerbulDB`; a service running
under another Windows identity must be checked separately. This migration does
not change either permission. Therefore this authorization boundary is a deployment
prerequisite, not a protection already provided by the read-only Plus code.

`active` rows whose `ExpiresAtUtc` has passed do not grant entitlement and do
not block a contiguous `scheduled` renewal. Their status can later be changed
to `expired` for housekeeping; this is not required for entitlement timing.
