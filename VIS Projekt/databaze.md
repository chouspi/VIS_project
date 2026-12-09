# Databáze

Aplikace eviduje opravy zařízení, která jsou nainstalovaná u zákazníků v rámci projektů.
Databáze má šest tabulek pro evidenci a k nim samostatnou tabulku `Users` pro přihlášení.
Diagram je v `databaze.pdf`, skript pro vytvoření v `create_mssql.sql` (SQL Server) a ukázková data v `seed_mssql.sql`.

## Tabulky

**Customers** - zákazníci. Povinné je jen jméno, kontakt a adresa se doplní, pokud je známe.
`updatedAt` se mění při každé úpravě a slouží ke kontrole, jestli záznam mezitím neupravil někdo jiný.

**Projects** - zakázky u zákazníka, na kterých se zařízení instalují. Každý projekt patří jednomu zákazníkovi.
`place` je místo realizace, `endDate` zůstane prázdné, dokud projekt běží.

**DeviceTypes** - číselník typů zařízení (např. servomotor). `isActive` říká, jestli se typ ještě nabízí
při přidávání nového zařízení. Klíč je `int`, protože jde o krátký číselník.

**Devices** - konkrétní nainstalovaná zařízení. Sériové číslo musí být unikátní v rámci typu.

**Repairs** - opravy. `workOrder` je číslo zakázky, pod kterým se oprava vede, a je unikátní.
Oprava se při příjmu vytvoří jako otevřená, při uzavření se vyplní `outDate`, které nesmí být dřív než `inDate`.
Zákazníka a projekt není potřeba ukládat znovu, dají se dohledat přes zařízení.

**RepairWorks** - seznam prací u opravy (co se dělalo, kolik hodin a za kolik).
Při smazání opravy se její práce smažou s ní.

**Users** - účty pro přihlášení do aplikace. Tabulka nemá vazbu na zbytek databáze.
Heslo je uložené jako prostý text, protože jde jen o školní projekt.
