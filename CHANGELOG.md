# Changelog

Barcha muhim o'zgarishlar shu faylda qayd etiladi.
Format: [Keep a Changelog](https://keepachangelog.com/), versiyalash:
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.5.0] - 2026-12-04

### Added

- `BIMWALLHEIGHT` — tanlangan devor(lar) balandligini o'zgartirish; oxirgi
  qiymat registrda eslab qolinadi.
- `WallData.Height` — devor balandligi Xrecord ichida (standart 3000 mm);
  eski 0.4.0 chizmalari balandliksiz o'qiladi.
- Avtomatik o'lchamlar (`BIMCAD-DIM`): devor uzunligi va har bir ochilishning
  devor boshidan masofasi; devor qayta qurilganda yangilanadi.
- `BIMFINISH` — pardozlash maydoni jadvali: uzunlik, balandlik, prayom maydoni
  va sof maydon (m²).
- Ochilish balandligi Xrecordda (eshik 2100, deraza 1200 mm).

### Changed

- `BIMWALLSET` oynasida qalinlik bilan birga standart balandlik sozlanadi.
- Lenta va asosiy panelga yangi buyruqlar qo'shildi.

## [0.4.0] - 2026-12-03

### Added

- `BIMDOOR`, `BIMWINDOW` — devor ichida haqiqiy prayom (devor bo'laklarga
  bo'linadi).
- `BIMSLIDE` — eshik/derazani devor bo'ylab surish.
- Devor va ochilish ma'lumoti Xrecordda (`BIMCAD_WALL`, `BIMCAD_OPENING`).

## [0.3.0] - 2026-12-03

### Added

- `BIMWALL` — o'q bo'ylab belgilangan qalinlikda devor.
- `BIMWALLSET` — qalinlik (50–1000 mm) va presetlar.
- Lentada "Arxitektura" paneli.

## [0.2.0] - 2026-12-03

### Added

- `BIMINFO`, `BIMSPEC`, `BIMAREA`, `BIMROOMS`, `BIMPDF`, `BIMLAYERS`, `BIMABOUT`.
- Xona eksplikatsiyasi va PDF (birlashgan/alohida) chiqarish.
