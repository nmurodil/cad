# BimCAD — eslab qolish uchun reja va talablar

Bu fayl ataylab loyiha ichida saqlanadi: keyingi suhbatlarda men (agent) shu faylni o'qib,
foydalanuvchi talablarni qaytadan aytib bermasdan davom eta olaman.
Oxirgi yangilanish: 2026-12-03

## Hozirgi holat (ishlaydigan)

- Versiya: **0.4.0** (`bash build.sh` → `BimCAD_Setup.exe`, `BimCAD_Uninstall.exe`).
- O'rnatish: per-user `%APPDATA%\Autodesk\ApplicationPlugins\BimCAD.bundle`.
- Buyruqlar: `BIMCAD`, `BIMINFO`, `BIMSPEC`, `BIMAREA`, `BIMROOMS`, `BIMPDF`,
  `BIMLAYERS`, `BIMABOUT`, `BIMWALL`, `BIMWALLSET`, `BIMDOOR`, `BIMWINDOW`, `BIMSLIDE`.
- Devor: o'q bo'ylab belgilangan qalinlikda; ma'lumot Xrecord `BIMCAD_WALL`
  (o'q, qalinlik, ochilishlar ro'yxati) ichida.
- Eshik/deraza: devor ichida haqiqiy prayom (devor bo'laklarga bo'linadi),
  `BIMCAD-DOOR` / `BIMCAD-WINDOW` qatlamlarida; `BIMSLIDE` bilan devor bo'ylab suriladi.
- Tekshirish usuli: `accoreconsole` + `.scr` (tanlash uchun `last`), natija LISP bilan dump qilinadi.

## Saqlangan YANGI talablar (2026-12-03, hali boshlanmagan)

### T1. Chizishda o'lchamlar avtomatik chiqsin

- Devor chizilganda — **devor uzunligi** (o'qi bo'ylab) yozilsin.
- Eshik/deraza qo'yilganda — **devor chetidan qancha masofada** turgani yozilsin
  (devor boshidan ochilish o'rtasigacha yoki jambgacha).
- `BIMSLIDE` bilan surilganda o'lcham yangilanadi.
- Maqsad: chizmani o'lchash uchun qo'lda `DIMALIGNED`/`DIMLINEAR` qo'yish kerak bo'lmasin.

### T2. Devor balandligini tanlab o'zgartirish

- Har bir devor o'z balandligiga ega bo'lsin (doim bir xil emas — foydalanuvchi shunday dedi).
- Devor tanlanadi → balandlik kiritiladi (buyruq + kichik oyna, standart masalan 3000 mm).
- Balandlik devor ma'lumotida (Xrecord) saqlanadi, yangi devorlar uchun oxirgi qiymat eslab qolinadi.

### T3. Pardozlash ishlari hisobi osonlashsin

- Devor **maydoni** = uzunlik × balandlik, eshik/deraza prayomlari ayirib tashlanadi.
- `BIMSPEC` / xonalar jadvalida devor maydoni (m²) ustuni chiqsin.
- Maqsad: pardozlash (shtukatura/bo'yoq) hajmini qo'lda hisoblamaslik.

## Texnik reja (taxminiy, boshlanganda aniqlashtiriladi)

1. `WallData` ga `Height` maydoni qo'shiladi (Xrecord formati kengaytiriladi, eski chizmalar
   o'qilishi saqlanadi — maydon bo'lmasa standart 3000).
2. `BIMWALLHEIGHT` buyrug'i + balandlik oynasi; tanlangan devor(lar)ga qo'llanadi.
3. O'lchamlar: alohida `BIMCAD-DIM` qatlamida `RotatedDimension`/`AlignedDimension`;
   devor va ochilish obyektlari bilan bog'lanadi (Xrecord orqali), devor qayta qurilganda
   eski o'lchamlar o'chirilib, yangilari qo'yiladi.
4. `BIMSPEC` ga devor maydoni ustuni; prayom yuzasi (kenglik × balandlik) ayriladi.
5. Har qadam `accoreconsole` bilan tekshiriladi, keyin `bash build.sh` va `/silent` o'rnatish.

## Keyingi qadamlar tartibi

1. T2 (balandlik) — poydevor, chunki T3 shunga tayanadi.
2. T1 (o'lchamlar) — devor va ochilishlar uchun.
3. T3 (maydon / pardozlash hisobi).

## Eslatmalar (muhim texnik tafsilotlar)

- Git Bash'da o'rnatuvchi: `MSYS2_ARG_CONV_EXCL='*' ./BimCAD_Setup.exe /silent`
  (aks holda `/silent` yo'lga aylanib, oyna osilib qoladi).
- `accoreconsole`da `/i`, `/s` uchun ham `MSYS2_ARG_CONV_EXCL='*'` shart; `.scr` CRLF bo'lsin.
- `accoreconsole`da nuqta bilan obyekt tanlash ishlamaydi (grafik ko'rinish yo'q) — testda `last`.
- Devor burchaklari hali kesishmaydi; ustma-ust ochilishlar tekshirilmaydi; grip bilan sljit yo'q.
