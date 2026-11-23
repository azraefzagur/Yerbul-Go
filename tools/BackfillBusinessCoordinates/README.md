# Missing business coordinates

Run the tool without arguments to preview the count and first 50 IDs of businesses with a nonempty address and **both** coordinates missing. It makes no geocoding requests or writes. Rows with only one coordinate are counted separately for manual review. No schema change is needed.

Set `YERBUL_BACKFILL_CONNECTION` to the database connection string and run:

```powershell
dotnet run --project tools/BackfillBusinessCoordinates
```

Review the count and scope before any bulk update. An update requires an explicit matching count and a Nominatim-compatible endpoint that is approved for batch use or self-hosted:

```powershell
$env:YERBUL_GEOCODER_ENDPOINT = 'https://your-approved-geocoder.example/search'
$env:YERBUL_GEOCODER_USER_AGENT = 'YerBulGo/1.0 (+https://github.com/elifkoken/YerBulGo)'
dotnet run --project tools/BackfillBusinessCoordinates -- --apply --expected-count=<preview-count>
```

The public OSM Nominatim endpoint is deliberately refused for bulk runs. The tool uses the same precision checks as address saves. Every update checks the original address and timestamp again, and only fills rows whose two coordinates are still null. Failed or ambiguous addresses remain untouched for manual correction. A second run sees only unfinished rows.
