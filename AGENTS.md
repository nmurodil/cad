# BimCAD — loyiha qoidalari (agentlar uchun)

Bu fayl har bir sessiyada birinchi bo'lib o'qiladi. Undagi qoidalar majburiy.

## Til

- Foydalanuvchiga javob, kod izohlari va hujjatlar — **o'zbek tilida**.
- Buyruq nomlari va kod identifikatorlari — inglizcha, `BIM*` prefiksi bilan.

## Ish tugagach GitHub'ga saqlash (majburiy)

Har bir **tugatilgan** ishdan (yangi funksiya, xato tuzatish, hujjat o'zgarishi)
keyin, foydalanuvchi alohida so'ramasa ham:

```bash
bash build.sh                 # avval qurish va tekshirish
./save.sh "feat: qisqa tavsif"  # commit + push
```

- `save.sh` o'zi `git add -A`, `git commit` va `git push` qiladi.
- Commit xabari **Conventional Commits** formatida:
  `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`, `build:`.
- Bitta ish = bitta commit. Bir nechta bog'liq bo'lmagan ishni bitta commitga
  joylamang.
- Push qilishdan oldin `git status` toza bo'lishi shart emas — `save.sh` hammasini
  oladi, lekin `bin/`, `obj/`, `build/` va test natijalari `.gitignore` da.
- Versiya o'zgarsa: `src/BimCAD/BimCAD.csproj`, `Bundle/PackageContents.xml`,
  `src/BimCAD.Setup/Installer.cs` — uchtasi birga, so'ng `CHANGELOG.md` va
  `vX.Y.Z` teg.

## Tekshirish tartibi

1. `dotnet build src/BimCAD/BimCAD.csproj -c Release -v minimal` — 0 xato.
2. `accoreconsole` + `test/*.scr` bilan funksiyani tekshirish
   (`MSYS2_ARG_CONV_EXCL='*'` va CRLF `.scr` shart).
3. `bash build.sh` — `BimCAD_Setup.exe` yig'iladi.
4. `MSYS2_ARG_CONV_EXCL='*' ./BimCAD_Setup.exe /silent` — o'rnatish tekshiruvi.

## Kod qoidalari

- AutoCAD 2024, `net48`, `PlatformTarget=x64`; AutoCAD DLL'lari `Private=false`.
- Har bir obyekt ma'lumoti Xrecord ichida (`BIMCAD_WALL`, `BIMCAD_OPENING`,
  `BIMCAD_DIM`); eski formatdagi chizmalar o'qilishi saqlanadi.
- Devor qayta qurilganda faqat shu `wallId` ga tegishli chizmalar o'chiriladi.
- Yangi buyruq qo'shilsa: `PackageContents.xml`, `RibbonBuilder.cs`,
  `Dialogs.cs`, `AboutForm` va `README.md` yangilanadi.

## Muhim eslatmalar

- Git Bash'da `/silent` va `/i`, `/s` oldiga `MSYS2_ARG_CONV_EXCL='*'` qo'yiladi.
- Batafsil reja va talablar: `REJA.md`.
