# Postup implementace

Platí pro každou část, kterou uživatel zadá k implementaci.

- **Neon** (provider `antigravity`, model `gemini-4-neon`) píše kód a dělá všechny opravy.
  Spouští se přes `delegate_task`.
- **Claude** (hlavní session) řídí celý postup, zadává práci Neonu a dělá jedno ze dvou review.
- **GPT** (provider `codex`, model `gpt-6.2-astra`) dělá druhé review přes `delegate_task`.

Revieweři kód jen čtou a nic neupravují.

## Tři podmínky

1. **Jednoduchost** - kód je co nejjednodušší a na první pohled je jasné, co dělá. Žádná pokročilá
   nebo těžko čitelná syntaxe a žádná robustnost navíc nad to, co vyžaduje architektura.
2. **Architektura** - kód odpovídá navržené architektuře. Hlavně oba zdroje dat (SQL Server a JSON)
   a rozdělení do vrstev (prezentační, aplikační/služby, datová/DAO, připojení k úložišti).
   Architektura musí být koncepčně stejná jako ve staré aplikaci (`/srv/share/old_project`,
   popis v `architecture_and_other_principles.md`): stejné vrstvy, DAO s implementací pro SQL
   a JSON, Unit of Work s továrnou, nastavení z `.env` a stejné principy (transakce, optimistické
   zamykání, oprávnění ve službách). Kód může být jednodušší, ale ne jinak postavený.
   **Když review najde zásadní změnu konceptu oproti staré aplikaci, práce se zastaví a pokračuje
   se až po výslovném rozhodnutí uživatele.**
3. **Adresářová struktura** - soubory jsou uložené v adresářové struktuře, která je na první pohled
   co nejsrozumitelnější.

Navíc vždy platí zásadní pravidlo z `AGENTS.md`: všechny SQL dotazy jsou raw SQL přes
`Microsoft.Data.SqlClient`, žádný Entity Framework ani jiné ORM. Kontroluje se v každé fázi
a jeho porušení znamená, že fáze neprošla.

## Průběh

1. Uživatel napíše, co se má implementovat.
2. Claude to zadá Neonu a Neon to implementuje.
3. **Fáze 1 - jednoduchost.** Claude i GPT zkontrolují podmínku 1.
   - Když některý z nich najde problém, Claude předá připomínky Neonu, Neon kód upraví a fáze 1
     se opakuje.
   - Dál se jde, až Claude i GPT potvrdí, že podmínka je splněná.
4. **Fáze 2 - architektura.** Claude i GPT zkontrolují podmínku 2.
   - Opravy stejně jako ve fázi 1 dělá Neon a fáze se opakuje.
   - Dál se jde, až oba potvrdí, že podmínka je splněná.
5. **Fáze 3 - adresářová struktura.** Claude i GPT zkontrolují podmínku 3.
   - Opravy (přesun nebo přejmenování souborů) dělá Neon a fáze se opakuje.
   - Implementace je hotová, až oba potvrdí, že podmínka je splněná.
6. Claude uživateli shrne, co se implementovalo a jak dopadly všechny tři fáze.

Když oprava v pozdější fázi změní kód, revieweři v té fázi zároveň ověří, že změna neporušila
podmínky z předchozích fází.

## Podklady pro implementaci a review architektury

- `VIS Projekt/SRC/Latex/Analyza_KRA0745.tex` - hlavně technická specifikace a architektura systému
- `VIS Projekt/SRC/Diagram/komponenty.puml` - diagram komponent
- `VIS Projekt/SRC/Diagram/databaze.dbml` a `VIS Projekt/create_mssql.sql` - schéma databáze
- `VIS Projekt/SRC/Diagram/domena.puml` - model domény
- `VIS Projekt/SRC/Diagram/ui/*.puml` - návrh uživatelského rozhraní
- `/srv/share/old_project` - stará aplikace a `architecture_and_other_principles.md` jako vzor

## Zadání pro Neon

Každé zadání obsahuje, co se má implementovat, tři podmínky výše, podklady a u oprav přesný seznam
připomínek od reviewerů. Neon na konci vypíše, které soubory vytvořil nebo změnil.

## Zadání pro reviewery

Každé review dostane cestu k implementovaným souborům, jednu podmínku, kterou má posoudit, a
pokyn nic neupravovat. Odpověď musí obsahovat jasný verdikt (splněno / nesplněno) a u každého
problému soubor, řádek a konkrétní návrh opravy.
