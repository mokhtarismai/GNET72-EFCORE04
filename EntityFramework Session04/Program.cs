using EntityFramework_Session04.Data;
using EntityFramework_Session04.Menu;

using var db = new BankDbContext();

new BankMenu(db).Run();