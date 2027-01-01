using System;
using System.Collections.Generic;
using Empire.Core;

namespace Empire.Finance
{
    [Serializable]
    public sealed class LedgerAccount
    {
        public string Code;
        public string Name;
        public AccountType Type;
        public AccountCategory Category;
        public Money Balance;

        public LedgerAccount() { }

        public LedgerAccount(string code, string name, AccountType type, AccountCategory category)
        {
            Code = code;
            Name = name;
            Type = type;
            Category = category;
            Balance = Money.Zero;
        }
    }

    [Serializable]
    public sealed class LedgerEntryLine
    {
        public string AccountCode;
        public Money Debit;
        public Money Credit;
        public string Memo;

        public LedgerEntryLine() { }

        public LedgerEntryLine(string accountCode, Money debit, Money credit, string memo = "")
        {
            AccountCode = accountCode;
            Debit = debit;
            Credit = credit;
            Memo = memo;
        }
    }

    [Serializable]
    public sealed class JournalEntry
    {
        public string Id;
        public DateTime Date;
        public string Description;
        public string Reference;
        public List<LedgerEntryLine> Lines = new List<LedgerEntryLine>();

        public JournalEntry() { }

        public JournalEntry(DateTime date, string description, string reference = "")
        {
            Id = Guid.NewGuid().ToString("N");
            Date = date;
            Description = description;
            Reference = reference;
        }

        public Money TotalDebits()
        {
            long total = 0;
            for (int i = 0; i < Lines.Count; i++) total += Lines[i].Debit.Cents;
            return Money.FromCents(total);
        }

        public Money TotalCredits()
        {
            long total = 0;
            for (int i = 0; i < Lines.Count; i++) total += Lines[i].Credit.Cents;
            return Money.FromCents(total);
        }

        public bool IsBalanced() => TotalDebits() == TotalCredits();
    }

    /// <summary>
    /// Livro-razão com partidas dobradas. Toda transação deve balancear (débitos == créditos).
    /// </summary>
    [Serializable]
    public sealed class Ledger
    {
        public readonly Dictionary<string, LedgerAccount> Accounts = new Dictionary<string, LedgerAccount>();
        public readonly List<JournalEntry> Journal = new List<JournalEntry>(256);

        public Ledger()
        {
            SeedDefaultChartOfAccounts();
        }

        public void SeedDefaultChartOfAccounts()
        {
            AddAccount("1000", "Caixa", AccountType.Asset, AccountCategory.Cash);
            AddAccount("1100", "Contas a Receber", AccountType.Asset, AccountCategory.AccountsReceivable);
            AddAccount("1200", "Estoques", AccountType.Asset, AccountCategory.Inventory);
            AddAccount("1300", "Equipamentos", AccountType.Asset, AccountCategory.Equipment);
            AddAccount("1400", "Imóveis", AccountType.Asset, AccountCategory.Property);
            AddAccount("1500", "Propriedade Intelectual", AccountType.Asset, AccountCategory.IntellectualProperty);

            AddAccount("2000", "Contas a Pagar", AccountType.Liability, AccountCategory.AccountsPayable);
            AddAccount("2100", "Empréstimos", AccountType.Liability, AccountCategory.Loans);
            AddAccount("2200", "Impostos a Pagar", AccountType.Liability, AccountCategory.TaxesPayable);
            AddAccount("2300", "Salários a Pagar", AccountType.Liability, AccountCategory.SalariesPayable);

            AddAccount("3000", "Capital Social", AccountType.Equity, AccountCategory.Capital);
            AddAccount("3100", "Lucros Acumulados", AccountType.Equity, AccountCategory.RetainedEarnings);
            AddAccount("3200", "Dividendos", AccountType.Equity, AccountCategory.Dividends);

            AddAccount("4000", "Receita de Vendas", AccountType.Revenue, AccountCategory.SalesRevenue);
            AddAccount("4100", "Receita de Serviços", AccountType.Revenue, AccountCategory.ServiceRevenue);
            AddAccount("4200", "Receita Financeira", AccountType.Revenue, AccountCategory.InvestmentRevenue);

            AddAccount("5000", "Custo de Mercadorias/Serviços", AccountType.Expense, AccountCategory.CostOfGoodsSold);
            AddAccount("5100", "Salários", AccountType.Expense, AccountCategory.SalariesExpense);
            AddAccount("5200", "Aluguel", AccountType.Expense, AccountCategory.RentExpense);
            AddAccount("5300", "Marketing", AccountType.Expense, AccountCategory.MarketingExpense);
            AddAccount("5400", "Pesquisa e Desenvolvimento", AccountType.Expense, AccountCategory.ResearchExpense);
            AddAccount("5500", "Operações", AccountType.Expense, AccountCategory.OperationsExpense);
            AddAccount("5600", "Juros", AccountType.Expense, AccountCategory.InterestExpense);
            AddAccount("5700", "Impostos", AccountType.Expense, AccountCategory.TaxExpense);
            AddAccount("5800", "Depreciação", AccountType.Expense, AccountCategory.DepreciationExpense);
        }

        public void AddAccount(string code, string name, AccountType type, AccountCategory category)
        {
            if (!Accounts.ContainsKey(code))
            {
                Accounts[code] = new LedgerAccount(code, name, type, category);
            }
        }

        public LedgerAccount GetAccount(string code)
        {
            if (Accounts.TryGetValue(code, out LedgerAccount account))
            {
                return account;
            }
            throw new InvalidOperationException($"Conta contábil não encontrada: {code}");
        }

        public bool TryGetAccount(string code, out LedgerAccount account) => Accounts.TryGetValue(code, out account);

        public JournalEntry Post(DateTime date, string description, params LedgerEntryLine[] lines)
        {
            return Post(date, description, "", lines);
        }

        public JournalEntry Post(DateTime date, string description, string reference, params LedgerEntryLine[] lines)
        {
            JournalEntry entry = new JournalEntry(date, description, reference);
            for (int i = 0; i < lines.Length; i++)
            {
                entry.Lines.Add(lines[i]);
            }

            if (entry.Lines.Count < 2)
            {
                throw new InvalidOperationException("Lançamento contábil requer ao menos 2 linhas.");
            }

            if (!entry.IsBalanced())
            {
                throw new InvalidOperationException($"Lançamento desbalanceado: débitos={entry.TotalDebits().ToRawString()} créditos={entry.TotalCredits().ToRawString()} ({description})");
            }

            for (int i = 0; i < entry.Lines.Count; i++)
            {
                LedgerEntryLine line = entry.Lines[i];
                if (!Accounts.TryGetValue(line.AccountCode, out LedgerAccount account))
                {
                    throw new InvalidOperationException($"Conta inexistente no lançamento: {line.AccountCode}");
                }

                if (line.Debit.Cents < 0 || line.Credit.Cents < 0)
                {
                    throw new InvalidOperationException("Débito/crédito não pode ser negativo.");
                }

                ApplyLine(account, line);
            }

            Journal.Add(entry);
            return entry;
        }

        private static void ApplyLine(LedgerAccount account, LedgerEntryLine line)
        {
            long delta;
            if (AccountRules.DebitIncreases(account.Type))
            {
                delta = line.Debit.Cents - line.Credit.Cents;
            }
            else
            {
                delta = line.Credit.Cents - line.Debit.Cents;
            }

            account.Balance = Money.FromCents(account.Balance.Cents + delta);
        }

        public Money GetBalance(string code) => GetAccount(code).Balance;

        public Money SumByType(AccountType type)
        {
            long total = 0;
            foreach (KeyValuePair<string, LedgerAccount> kv in Accounts)
            {
                if (kv.Value.Type == type)
                {
                    total += kv.Value.Balance.Cents;
                }
            }
            return Money.FromCents(total);
        }

        public Money TotalAssets() => SumByType(AccountType.Asset);
        public Money TotalLiabilities() => SumByType(AccountType.Liability);
        public Money TotalEquity() => SumByType(AccountType.Equity);
        public Money TotalRevenue() => SumByType(AccountType.Revenue);
        public Money TotalExpenses() => SumByType(AccountType.Expense);

        public Money NetIncome() => TotalRevenue() - TotalExpenses();

        /// <summary>
        /// Valida equação contábil: Ativo = Passivo + PL + (Receita - Despesa).
        /// </summary>
        public bool IsBalanced()
        {
            Money left = TotalAssets();
            Money right = TotalLiabilities() + TotalEquity() + NetIncome();
            return left == right;
        }

        public FinancialSnapshot CreateSnapshot(DateTime date)
        {
            return new FinancialSnapshot
            {
                Date = date,
                Cash = GetBalance("1000"),
                TotalAssets = TotalAssets(),
                TotalLiabilities = TotalLiabilities(),
                TotalEquity = TotalEquity(),
                Revenue = TotalRevenue(),
                Expenses = TotalExpenses(),
                NetIncome = NetIncome(),
                IsBalanced = IsBalanced()
            };
        }

        /// <summary>
        /// Reconstroi saldos a partir de um jornal ja existente (para load). Nao revalida, confia no journal salvo.
        /// </summary>
        public void RebuildFromJournal(List<JournalEntry> savedJournal)
        {
            foreach (KeyValuePair<string, LedgerAccount> kv in Accounts)
            {
                kv.Value.Balance = Empire.Core.Money.Zero;
            }
            Journal.Clear();
            if (savedJournal == null) return;
            for (int i = 0; i < savedJournal.Count; i++)
            {
                JournalEntry entry = savedJournal[i];
                if (entry == null || entry.Lines == null) continue;
                for (int j = 0; j < entry.Lines.Count; j++)
                {
                    LedgerEntryLine line = entry.Lines[j];
                    if (line == null) continue;
                    if (Accounts.TryGetValue(line.AccountCode, out LedgerAccount account))
                    {
                        ApplyLine(account, line);
                    }
                }
                Journal.Add(entry);
            }
        }
    }

    [Serializable]
    public sealed class FinancialSnapshot
    {
        public DateTime Date;
        public Money Cash;
        public Money TotalAssets;
        public Money TotalLiabilities;
        public Money TotalEquity;
        public Money Revenue;
        public Money Expenses;
        public Money NetIncome;
        public bool IsBalanced;
    }
}
