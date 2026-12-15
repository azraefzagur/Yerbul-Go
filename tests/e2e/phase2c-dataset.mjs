import assert from 'node:assert/strict';
import { readFile, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { results, db, base, sql } from './helpers/phase2b.mjs';

const path = resolve(results, 'phase2c-dataset.json');
async function ensureCategory(name, slug) {
  let id = Number(await sql(`SELECT TOP(1) Id FROM Categories WHERE Slug=N'${slug}'`));
  if (!id) {
    id = Number(await sql(`INSERT INTO Categories(Name,Slug,SortOrder,IsActive) OUTPUT INSERTED.Id VALUES(N'${name}',N'${slug}',50,1)`));
  }
  assert.ok(id > 0);
  return id;
}
const marketCategoryId = await ensureCategory('Marketler','phase2c-markets');
const pharmacyCategoryId = await ensureCategory('Eczaneler','phase2c-pharmacies');
try {
  const previous = JSON.parse(await readFile(path, 'utf8'));
  if (previous.db === db) {
    await sql(`UPDATE Businesses SET CategoryId=${marketCategoryId} WHERE Id=${previous.businesses.market.id};
      UPDATE Businesses SET CategoryId=${pharmacyCategoryId} WHERE Id=${previous.businesses.pharmacy.id};
      UPDATE Businesses SET OpenTime='02:00', CloseTime='03:00' WHERE Id=${previous.businesses.closed.id};`);
    previous.businesses.market.categoryId = marketCategoryId;
    previous.businesses.pharmacy.categoryId = pharmacyCategoryId;
    await writeFile(path,JSON.stringify(previous,null,2));
    process.stdout.write('Existing Phase 2C dataset updated\n'); process.exit(0);
  }
} catch { /* Fresh isolated database. */ }

const stamp = Date.now();
const rows = [
  ['coffee', 'Uygun Kahve', 2, 39.9209, 32.8542, 'approved', 90, {wifi:true,sockets:true}],
  ['expensive', 'Pahalı Restoran', 1, 39.9218, 32.8550, 'approved', 680, {}],
  ['budget', 'Ekonomik Lokanta', 1, 39.9222, 32.8547, 'approved', 160, {}],
  ['market', 'Mahalle Marketi', marketCategoryId, 39.9211, 32.8560, 'approved', null, {}],
  ['pharmacy', 'Merkez Eczane', pharmacyCategoryId, 39.9215, 32.8538, 'approved', null, {}],
  ['campaign', 'Kampanyalı Kafe', 2, 39.9220, 32.8552, 'approved', 130, {wifi:true}],
  ['expired', 'Eski Kampanya Kafe', 2, 39.9219, 32.8545, 'approved', 120, {}],
  ['closed', 'Kapalı Restoran', 1, 39.9207, 32.8558, 'approved', 150, {}],
  ['pending', 'Bekleyen Kafe', 2, 39.9206, 32.8544, 'pending', 80, {}],
  ['rejected', 'Reddedilen Kafe', 2, 39.9205, 32.8545, 'rejected', 80, {}],
  ['inactive', 'Pasif Kafe', 2, 39.9204, 32.8546, 'inactive', 80, {}],
  ['outside', 'Uzak Kafe', 2, 39.9800, 32.9500, 'approved', 100, {}]
];
const created = {};
for (const [key,name,categoryId,latitude,longitude,state,price,amenities] of rows) {
  const email = `phase2c-${key}-${stamp}@yerbulgo.test`;
  const response = await fetch(base + '/api/auth/register', {
    method:'POST', headers:{'Content-Type':'application/json','X-Requested-With':'XMLHttpRequest'},
    body:JSON.stringify({email,password:'Phase2C-Owner-Password-1234!',accountType:'business',
      fullName:`Phase2C ${key}`, businessName:`Phase2C ${name} ${stamp}`,categoryId,cityId:'2',districtId:'4',
      address:`Synthetic ${key} Street, Ankara`,latitude,longitude,manualPinSelected:true})
  });
  const body = await response.json();
  assert.equal(response.status,200,JSON.stringify(body));
  const id = Number(body.businessId) || Number(await sql(`SELECT b.Id FROM Businesses b JOIN Users u ON u.Id=b.OwnerUserId WHERE u.Email=N'${email}'`));
  assert.ok(id > 0);
  const approved = state === 'approved' || state === 'inactive' ? 1 : 0;
  const active = state === 'inactive' ? 0 : 1;
  const features = Object.entries(amenities).reduce(
    (expression,[feature,value]) => `JSON_MODIFY(${expression}, '$.${feature}', CAST(${value ? 1 : 0} AS bit))`, "N'{}'");
  await sql(`UPDATE Businesses SET IsApproved=${approved}, IsActive=${active}, Amenities=${features},
    OpenTime=${key === 'closed' ? "'02:00'" : "'00:00'"}, CloseTime=${key === 'closed' ? "'03:00'" : "'23:59'"}
    WHERE Id=${id};`);
  if (price != null) await sql(`DECLARE @categoryId int; INSERT INTO MenuCategories(BusinessId,Name,SortOrder,IsActive)
    VALUES(${id},N'Test Menu',0,1); SET @categoryId=SCOPE_IDENTITY();
    INSERT INTO MenuItems(BusinessId,CategoryId,Name,Description,Price,IsActive,SortOrder)
    VALUES(${id},@categoryId,N'Sentetik ürün',N'Entegrasyon testi',${price},1,0);`);
  created[key] = {id,name,categoryId,latitude,longitude,state,price};
}
for (const [key, dates] of [['campaign', 'active'], ['expired', 'expired']]) {
  const id = created[key].id;
  const start = dates === 'active' ? 'DATEADD(day,-1,CONVERT(date,GETDATE()))' : 'DATEADD(day,-10,CONVERT(date,GETDATE()))';
  const end = dates === 'active' ? 'DATEADD(day,1,CONVERT(date,GETDATE()))' : 'DATEADD(day,-5,CONVERT(date,GETDATE()))';
  await sql(`INSERT INTO Campaigns(BusinessId,Title,Description,FixedPrice,StartDate,EndDate,StartTime,EndTime,Status,IsActive)
    VALUES(${id},N'Phase2C fırsat',N'Sentetik kampanya',100,${start},${end},N'00:00',N'23:59',N'published',1);`);
}
const dataset = {db,location:{latitude:39.9210,longitude:32.8544},businesses:created};
await writeFile(path,JSON.stringify(dataset,null,2));
process.stdout.write(`Created ${rows.length} synthetic businesses in ${db}\n`);
