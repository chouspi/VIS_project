# SmokeTest

Konzolový test služeb aplikace Servisní evidence (`AuthenticationService`, `RepairsService`, `CustomersService`, `DevicesService`) nad JSON úložištěm i nad SQL Serverem.

Tato složka nepatří do odevzdání v `VIS Projekt/`. Projekt si zdrojové soubory aplikace pouze odkazuje relativní cestou z `../VIS Projekt/SRC/App/`.

## Spuštění na Windows

Spouštějte ze složky `SmokeTest`:

- SQL režim (výchozí):
  `dotnet run -- sql`
- SQL režim s vlastním připojovacím řetězcem a ponecháním testovací databáze:
  `dotnet run -- sql "<connection string>" --keep`
- JSON režim:
  `dotnet run -- json`

## Jak režimy pracují

- `sql`: připojí se k `master` (výchozí instance `localhost\SQLEXPRESS01` s integrovaným přihlášením), znovu vytvoří testovací databázi `VisDbTest`, spustí `create_mssql.sql` a `seed_mssql.sql` ze složky `VIS Projekt`, provede testovací scénáře a na konci databázi `VisDbTest` smaže (pokud není předán argument `--keep`).
- `json`: zkopíruje `VIS Projekt/SRC/App/data.json` do dočasného souboru, provede scénáře a dočasný soubor smaže.

Program vypisuje `[OK]` / `[CHYBA]` u každého kroku a při jakékoli chybě končí s návratovým kódem `1`.
