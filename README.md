# BimCAD

AutoCAD 2024 uchun arxitektura plagini: devor, eshik, deraza, o'lchamlar,
pardozlash hisobi va loyiha hujjatlari (spetsifikatsiya, eksplikatsiya, PDF).

Loyiha OsonCAD va Revit uslubidagi ish tartibini AutoCAD'da takrorlaydi:
devor o'q bo'ylab belgilangan qalinlikda chiziladi, eshik/deraza devor ichida
haqiqiy prayom sifatida ochiladi va devor bo'ylab suriladi.

## Imkoniyatlar

- **Devor** — o'q bo'ylab zanjir, qalinlik 50–1000 mm, standart balandlik.
- **Balandlik** — har bir devor o'z balandligiga ega, tanlab o'zgartiriladi.
- **Eshik/deraza** — devor ichida prayom, `BIMSLIDE` bilan surish.
- **Avtomatik o'lchamlar** — devor uzunligi va ochilish masofalari `BIMCAD-DIM`
  qatlamida; sljitda avtomatik yangilanadi.
- **Pardozlash hisobi** — devor maydoni (uzunlik × balandlik − prayomlar), m².
- **Hujjatlar** — spetsifikatsiya, maydon, xonalar eksplikatsiyasi, PDF.

## Buyruqlar

| Buyruq | Vazifasi |
| --- | --- |
| `BIMCAD` | Asosiy panel |
| `BIMINFO` | Loyiha ma'lumotlari (nom, kod, buyurtmachi, masshtab) |
| `BIMWALL` | Devor chizish (o'q bo'ylab) |
| `BIMWALLSET` | Qalinlik va standart balandlik |
| `BIMWALLHEIGHT` | Tanlangan devor balandligini o'zgartirish |
| `BIMDOOR` | Eshik qo'yish |
| `BIMWINDOW` | Deraza qo'yish |
| `BIMSLIDE` | Eshik/derazani devor bo'ylab surish |
| `BIMFINISH` | Pardozlash maydoni jadvali |
| `BIMSPEC` | Spetsifikatsiya jadvali |
| `BIMAREA` | Maydon hisobi |
| `BIMROOMS` | Xonalar eksplikatsiyasi |
| `BIMPDF` | PDF ga chiqarish |
| `BIMLAYERS` | Standart qatlamlar |
| `BIMABOUT` | Ilova haqida |

## O'rnatish

1. `bash build.sh` — `BimCAD_Setup.exe` va `BimCAD_Uninstall.exe` yig'iladi.
2. `BimCAD_Setup.exe` ni ishga tushiring (yoki `/silent` bilan jim o'rnatish).
3. Plagin per-user o'rnatiladi:
   `%APPDATA%\Autodesk\ApplicationPlugins\BimCAD.bundle`.
4. AutoCAD 2024 ni qayta ishga tushiring — lentada **BimCAD** tabi paydo bo'ladi.

Olib tashlash: `BimCAD_Uninstall.exe`.

## Qurish

Talablar: Windows, .NET SDK, AutoCAD 2024
(`C:\Program Files\Autodesk\AutoCAD 2024`, boshqa joyda bo'lsa `AutoCADDir`).

```bash
dotnet build src/BimCAD/BimCAD.csproj -c Release -v minimal
bash build.sh
```

## Repozitoriy tuzilishi

```
src/BimCAD/            plagin manba kodi (net48)
  WallData.cs          devor/ochilish ma'lumoti (Xrecord)
  WallGeometry.cs      devor korpusi va prayomlarni qayta qurish
  Walls.cs             BIMWALL, BIMWALLSET, BIMWALLHEIGHT
  Openings.cs          BIMDOOR, BIMWINDOW, BIMSLIDE
  Dimensions.cs        avtomatik o'lchamlar
  Finish.cs            pardozlash hisobi
  Commands.cs          BIMSPEC, BIMAREA, qatlamlar, jadval
  Rooms.cs             xonalar eksplikatsiyasi
  PdfExport.cs         PDF chiqarish
  Dialogs.cs           WinForms oynalari
  RibbonBuilder.cs     lenta (ribbon)
  Bundle/              PackageContents.xml
src/BimCAD.Setup/      o'rnatuvchi
src/BimCAD.Uninstall/  olib tashlash
test/                  accoreconsole test skriptlari
```

## Versiya va o'zgarishlar

[Semantic Versioning](https://semver.org/) va
[Keep a Changelog](https://keepachangelog.com/) — `CHANGELOG.md`.
Joriy versiya: **0.5.0**.

## Litsenziya

Loyiha egasi ruxsatisiz tarqatilmaydi.
