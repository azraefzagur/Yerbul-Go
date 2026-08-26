-- 81 İl ve örnek ilçeler/mahalleler
-- Tam listeyi Diyanet / Nüfus müdürlüğü API veya statik JSON kaynaklarından projeye dahil edebilirsiniz.
-- Aşağıda prototip testleri için örnek veriler eklenmiştir.

INSERT INTO Cities (Name, SortOrder) VALUES 
('İstanbul', 1),
('Ankara', 2),
('İzmir', 3),
('Trabzon', 4);

-- İstanbul İlçeleri
INSERT INTO Districts (CityId, Name) VALUES 
(1, 'Kadıköy'),
(1, 'Beşiktaş'),
(1, 'Şişli');

-- Ankara İlçeleri
INSERT INTO Districts (CityId, Name) VALUES 
(2, 'Çankaya'),
(2, 'Yenimahalle');

-- İzmir İlçeleri
INSERT INTO Districts (CityId, Name) VALUES 
(3, 'Konak'),
(3, 'Bornova');

-- Trabzon İlçeleri
INSERT INTO Districts (CityId, Name) VALUES 
(4, 'Ortahisar'),
(4, 'Akçaabat'),
(4, 'Yomra');

-- Kadıköy Mahalleleri
INSERT INTO Neighborhoods (DistrictId, Name) VALUES 
(1, 'Moda'),
(1, 'Fenerbahçe'),
(1, 'Caddebostan');

-- Ortahisar Mahalleleri
INSERT INTO Neighborhoods (DistrictId, Name) VALUES 
(8, 'Boztepe'),
(8, 'Çukurçayır'),
(8, 'Kalkınma');

-- Diller
INSERT INTO Languages (Code, Name, NativeName, IsActive, IsDefault, SortOrder) VALUES 
('tr', 'Türkçe', 'Türkçe', 1, 1, 1),
('en', 'İngilizce', 'English', 1, 0, 2),
('ar', 'Arapça', 'العربية', 1, 0, 3);

-- Kategoriler
INSERT INTO Categories (Name, Slug, MapIcon, SortOrder) VALUES 
('Restoranlar', 'restoranlar', 'utensils', 1),
('Kafeler', 'kafeler', 'coffee', 2),
('Otel & Konaklama', 'otel', 'bed', 3),
('Sağlık & Güzellik', 'saglik-guzellik', 'heart', 4);
