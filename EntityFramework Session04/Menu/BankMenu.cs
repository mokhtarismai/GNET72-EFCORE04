using EntityFramework_Session04.Data;
using EntityFramework_Session04.Models;
using Microsoft.EntityFrameworkCore;
using static EntityFramework_Session04.Menu.ConsoleHelper;

namespace EntityFramework_Session04.Menu;

public class BankMenu
{
    private readonly BankDbContext _db;

    public BankMenu(BankDbContext db)
    {
        _db = db;
    }

    public void Run()
    {
        while (true)
        {
            Console.Clear();
            ShowMenu();

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (choice == "0")
            {
                Info("Goodbye!");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1": AddCustomer(); break;
                    case "2": OpenAccount(); break;
                    case "3": UpdateAccountStatus(); break;
                    case "4": RemoveAccountFromCustomer(); break;
                    case "5": ListCustomers(); break;
                    default: Error("Invalid choice. Please enter 0-5."); break;
                }
            }
            catch (DbUpdateException ex)
            {
                Error($"Database error: {ex.InnerException?.Message ?? ex.Message}");
            }

            Pause();
        }
    }

    private static void ShowMenu()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("   National Bank - Management");
        Console.WriteLine("========================================");
        Console.WriteLine("  1) Add a new Customer");
        Console.WriteLine("  2) Open a new Account for a Customer");
        Console.WriteLine("  3) Update Account Status (Active / Closed)");
        Console.WriteLine("  4) Remove an Account from a Customer");
        Console.WriteLine("  5) List all Customers (with accounts)");
        Console.WriteLine("  0) Exit");
        Console.WriteLine("----------------------------------------");
        Console.Write("  Enter choice: ");
    }

    private static void NotImplemented() => Info("Not implemented yet.");

    // -------1) Add Customer---------------
    private void AddCustomer()
    {
        Console.WriteLine("--- Add New Customer ---");

        string fullName = ReadRequired("Full Name", 150);
        string nationalId = ReadDigits("National ID", 10, 14);

        if (_db.Customers.Any(c => c.NationalId == nationalId))
        {
            Error("A customer with this National ID already exists.");
            return;
        }

        DateOnly dob = ReadDate("Date of Birth");
        string email = ReadEmail("Email");
        string phone = ReadPhone("Phone");
        string address = ReadRequired("Address", 250);
        CustomerType type = ReadEnum<CustomerType>("Customer Type");

        var customer = new Customer
        {
            FullName = fullName,
            NationalId = nationalId,
            DateOfBirth = dob,
            Email = email,
            PhoneNumber = phone,
            Address = address,
            CustomerType = type
        };

        _db.Customers.Add(customer);
        _db.SaveChanges();

        Console.WriteLine();
        Success($"Customer created successfully. CustomerId = {customer.Id}");
    }
    // ------------------------------------------------ 2) Open Account
    private void OpenAccount()
    {
        Console.WriteLine("--- Open New Account ---");

        string accountNumber = ReadRequired("Account Number", 20);
        AccountType accountType = ReadEnum<AccountType>("Account Type");
        string branchCode = ReadRequired("Branch Code", 10).ToUpperInvariant();
        int customerId = ReadInt("Customer Id");
        OwnershipType role = ReadEnum<OwnershipType>("Ownership Role");

        Info($"Validating branch '{branchCode}' and customer #{customerId}...");

        if (!_db.Branches.Any(b => b.Code == branchCode))
        {
            Error($"Branch '{branchCode}' does not exist.");
            return;
        }

        if (!_db.Customers.Any(c => c.Id == customerId))
        {
            Error($"Customer #{customerId} does not exist.");
            return;
        }

        Account? account = _db.Accounts
                              .Include(a => a.CustomerAccounts)
                              .FirstOrDefault(a => a.AccountNumber == accountNumber);

        if (account is null)
        {
           
            if (role != OwnershipType.Primary)
            {
                Error("A new account must start with a Primary owner. CoHolders can be added afterwards.");
                return;
            }

            account = new Account
            {
                AccountNumber = accountNumber,
                AccountType = accountType,
                BranchCode = branchCode,
                CurrentBalance = 0m,
                OpeningDate = DateOnly.FromDateTime(DateTime.Today)
            };
            _db.Accounts.Add(account);
        }
        else
        {
           
            if (account.CustomerAccounts.Any(ca => ca.CustomerId == customerId))
            {
                Error("This customer is already linked to this account.");
                return;
            }

            if (role == OwnershipType.Primary &&
                account.CustomerAccounts.Any(ca => ca.OwnershipType == OwnershipType.Primary))
            {
                Error("This account already has a Primary owner.");
                return;
            }
        }

        _db.CustomerAccounts.Add(new CustomerAccount
        {
            CustomerId = customerId,
            Account = account,
            OwnershipType = role,
            OwnershipStartDate = DateOnly.FromDateTime(DateTime.Today),
            AccountStatus = AccountStatus.Active
        });

        _db.SaveChanges();
        Success($"Account '{accountNumber}' created and linked to customer {customerId} as {role} owner.");
    }
    // ------------------------------------------------ 3) Update Account Status
    private void UpdateAccountStatus()
    {
        Console.WriteLine("--- Update Account Status ---");

        string accountNumber = ReadRequired("Account Number", 20);
        int customerId = ReadInt("Customer Id");

        CustomerAccount? link = FindLink(accountNumber, customerId);
        if (link is null)
        {
            Error("No link found between this account and this customer.");
            return;
        }

        AccountStatus newStatus = ReadEnum<AccountStatus>("New Status");

        link.AccountStatus = newStatus;
        _db.SaveChanges();

        Success($"Status updated to {newStatus}.");
    }

    // ------------------------------------------------ 4) Remove Account From Customer
    private void RemoveAccountFromCustomer()
    {
        Console.WriteLine("--- Remove Account From Customer ---");

        string accountNumber = ReadRequired("Account Number", 20);
        int customerId = ReadInt("Customer Id");

        CustomerAccount? link = FindLink(accountNumber, customerId);
        if (link is null)
        {
            Error("No link found between this account and this customer.");
            return;
        }

        bool lastOwner = !_db.CustomerAccounts
                             .Any(ca => ca.AccountNumber == accountNumber && ca.CustomerId != customerId);
        bool hasTransactions = _db.Transactions.Any(t => t.AccountNumber == accountNumber);

        _db.CustomerAccounts.Remove(link);

       
        if (lastOwner && !hasTransactions)
            _db.Accounts.Remove(link.Account);

        _db.SaveChanges();

        Console.WriteLine();
        Success("  Ownership link deleted.");

        if (lastOwner && !hasTransactions)
            Info($"      That was the last owner - account '{accountNumber}' was also removed.");
        else if (lastOwner)
            Info($"      That was the last owner, but account '{accountNumber}' has transactions, so it was kept.");
    }

    // ------------------------------------------------ Helper
    private CustomerAccount? FindLink(string accountNumber, int customerId)
    {
        return _db.CustomerAccounts
                  .Include(ca => ca.Account)
                  .FirstOrDefault(ca => ca.AccountNumber == accountNumber && ca.CustomerId == customerId);
    }
    // ------------------------------------------------ 5) List Customers (Eager Loading)
    private void ListCustomers()
    {
        Console.WriteLine("--- All Customers ---");
        Console.WriteLine();

        List<Customer> customers = _db.Customers
            .AsNoTracking()
            .Include(c => c.CustomerAccounts)
                .ThenInclude(ca => ca.Account)
                    .ThenInclude(a => a.Branch)
            .OrderBy(c => c.Id)
            .ToList();

        if (customers.Count == 0)
        {
            Info("  (no customers yet)");
            return;
        }

        foreach (Customer c in customers)
        {
            Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");

            if (c.CustomerAccounts.Count == 0)
            {
                Console.WriteLine("      (no accounts)");
                continue;
            }

            foreach (CustomerAccount ca in c.CustomerAccounts)
            {
                Account a = ca.Account;

                Console.WriteLine(
                    $"      {a.AccountNumber,-10} {a.AccountType,-9} Balance: {a.CurrentBalance,12:N2}   " +
                    $"{ca.OwnershipType,-8} {ca.AccountStatus,-7} @ {a.Branch.Name}");
            }
        }
    }

}