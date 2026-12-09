# AGENTS.md

## Zásadní pravidlo: jen raw SQL

Všechny dotazy do databáze se píšou jako čisté SQL (raw SQL) přes `Microsoft.Data.SqlClient`
(`SqlCommand` s parametry). Žádný Entity Framework, Dapper, LINQ to SQL ani jiné ORM nebo
generátor dotazů. Toto pravidlo nemá výjimky a platí pro veškerý kód i pro všechny agenty,
kteří kód píšou nebo kontrolují.

## Starý projekt

Původní WPF aplikace (C#, .NET 9, SQL Server a JSON úložiště) je přesunutá do `../old_project`
(`/srv/share/old_project`). Je tam celý kód, skripty `data/create-visdb.sql` a `data/seed.sql`,
`data.json` a popis architektury v `architecture_and_other_principles.md`. Slouží jako podklad,
nová práce se do něj nedělá. Nové schéma databáze v `VIS Projekt/` se od něj liší.

## Odevzdávací složka

Složka `VIS Projekt/` je odevzdávací složka školního projektu. Všechno, co v ní je, se odevzdává
a čte ho vyučující.

Pravidla pro obsah této složky:

- Psát česky, věcně a jednoduše, tak jak by to napsal student. Žádné emoji, žádné dlouhé pomlčky,
  žádné úvodní ani závěrečné shrnující odstavce, žádné zbytečné tučné písmo a dlouhé výčty.
- Popisovat jen to, co v projektu opravdu je. Nepřidávat doporučení ani nápady na vylepšení.
- Nezmiňovat AI ani nástroje, kterými obsah vznikl.
- Komentáře v SQL a kódu krátké, bez diakritiky, jen tam, kde něco není zřejmé.
- Soubory držet malé: jen to, co je potřeba odevzdat.
- Dokumenty psát v LaTeXu jen se základními konstrukcemi (article, section, itemize, enumerate). Jediný povolený balíček je graphicx kvůli obrázkům. Zdroj patří do `SRC/Latex/`, výsledné PDF do kořene `VIS Projekt/`.

Obsah:

- `databaze.md` - popis tabulek databáze
- `databaze.pdf` - diagram databáze z dbdiagram.io (zdroj `SRC/Diagram/databaze.dbml`)
- `create_mssql.sql` - create skript pro SQL Server vygenerovaný z `databaze.dbml`
- `seed_mssql.sql` - ukázková data pro SQL Server (stejná jako `SRC/App/data.json` pro JSON úložiště)
- `Analyza_KRA0745.pdf` - analýza: vize, funkční specifikace (případy užití, use case diagram, diagramy aktivit), technická specifikace (model domény, podklady, technologie, postupy), architektura systému (vrstvy, fyzické rozložení, diagram komponent) a návrh uživatelského rozhraní (wireframy v PlantUML Salt v `SRC/Diagram/ui/`, bez komentářů). Zdroj `SRC/Latex/Analyza_KRA0745.tex`, diagramy v PlantUML v `SRC/Diagram/*.puml`. Nové části analýzy se přidávají na konec tohoto souboru.
