namespace Empire.Finance
{
    public enum AccountType
    {
        Asset = 0,
        Liability = 1,
        Equity = 2,
        Revenue = 3,
        Expense = 4
    }

    public enum AccountCategory
    {
        Cash,
        AccountsReceivable,
        Inventory,
        Equipment,
        Property,
        IntellectualProperty,
        AccountsPayable,
        Loans,
        TaxesPayable,
        SalariesPayable,
        Capital,
        RetainedEarnings,
        Dividends,
        SalesRevenue,
        ServiceRevenue,
        InvestmentRevenue,
        CostOfGoodsSold,
        SalariesExpense,
        RentExpense,
        MarketingExpense,
        ResearchExpense,
        OperationsExpense,
        InterestExpense,
        TaxExpense,
        DepreciationExpense,
        Other
    }

    public static class AccountRules
    {
        /// <summary>
        /// Ativo/Despesa aumentam no débito. Passivo/PL/Receita aumentam no crédito.
        /// </summary>
        public static bool DebitIncreases(AccountType type)
        {
            return type == AccountType.Asset || type == AccountType.Expense;
        }

        public static bool CreditIncreases(AccountType type)
        {
            return !DebitIncreases(type);
        }
    }
}
