namespace AspireMatrix.Shared;

public static class ResourceNames
{
    public const string Web = "webfrontend";
    public const string Catalog = "catalogservice";
    public const string Orders = "orderservice";
    public const string Payments = "paymentservice";
    public const string Notifications = "notificationservice";
    public const string Auth = "authservice";
    public const string Redis = "cache";
    public const string RabbitMq = "messaging";
    public const string Postgres = "postgres";

    public static class Db
    {
        public const string Catalog = "catalogdb";
        public const string Orders = "ordersdb";
        public const string Payments = "paymentsdb";
        public const string Notifications = "notificationsdb";
        public const string Auth = "authdb";
    }
}
