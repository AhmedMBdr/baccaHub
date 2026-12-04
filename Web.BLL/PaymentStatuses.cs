namespace Web.BLL;

public static class PaymentStatuses
{
    public const string Completed = "Completed";
    public const string PendingVerification = "PendingVerification";
    public const string Rejected = "Rejected";
}

public static class PaymentMethods
{
    public const string BankCard = "Bank Card";
    public const string VodafoneCash = "Vodafone Cash";
    public const string InstaPay = "InstaPay";
}
