-- Only the customer-facing plan name changes. The internal code and subscriptions remain intact.
UPDATE dbo.SubscriptionPlans
SET Name = N'YerBulGo Premium'
WHERE Code = N'plus' AND Name <> N'YerBulGo Premium';
