using AspireMatrix.Shared;

var builder = DistributedApplication.CreateBuilder(args);

var username = builder.AddParameter("username", secret: true);
var password = builder.AddParameter("password", secret: true);

var postgres = builder.AddPostgres(ResourceNames.Postgres)
    // The existing data volume uses the PostgreSQL 17 layout.
    .WithImageTag("17.6")
    .WithDataVolume()
    .WithPgAdmin();

var catalogDb = postgres.AddDatabase(ResourceNames.Db.Catalog);
var ordersDb = postgres.AddDatabase(ResourceNames.Db.Orders);
var paymentsDb = postgres.AddDatabase(ResourceNames.Db.Payments);
var notificationsDb = postgres.AddDatabase(ResourceNames.Db.Notifications);
var authDb = postgres.AddDatabase(ResourceNames.Db.Auth);

var messaging = builder.AddRabbitMQ(ResourceNames.RabbitMq, username, password)
    .WithDataVolume()
    .WithManagementPlugin();

var cache = builder.AddRedis(ResourceNames.Redis)
    .WithDataVolume()
    .WithRedisInsight(c => c.WithDataVolume());

var authService = builder.AddDotnetProject(ResourceNames.Auth, "../AspireMatrix.AuthService/AspireMatrix.AuthService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(authDb)
    .WaitFor(authDb);

var catalogService = builder.AddDotnetProject(ResourceNames.Catalog, "../AspireMatrix.CatalogService/AspireMatrix.CatalogService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(catalogDb)
    .WaitFor(catalogDb);

var orderService = builder.AddDotnetProject(ResourceNames.Orders, "../AspireMatrix.OrderService/AspireMatrix.OrderService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(catalogService)
    .WaitFor(catalogService)
    .WithReference(authService)
    .WaitFor(authService)
    .WithReference(ordersDb)
    .WaitFor(ordersDb);

var paymentService = builder.AddDotnetProject(ResourceNames.Payments, "../AspireMatrix.PaymentService/AspireMatrix.PaymentService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(paymentsDb)
    .WaitFor(paymentsDb);

orderService.WithReference(paymentService);

var notificationService = builder.AddDotnetProject(ResourceNames.Notifications, "../AspireMatrix.NotificationService/AspireMatrix.NotificationService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(notificationsDb)
    .WaitFor(notificationsDb);

builder.AddDotnetProject(ResourceNames.Web, "../AspireMatrix.Web/AspireMatrix.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(authService)
    .WaitFor(authService)
    .WithReference(catalogService)
    .WaitFor(catalogService)
    .WithReference(orderService)
    .WaitFor(orderService)
    .WithReference(paymentService)
    .WaitFor(paymentService)
    .WithReference(notificationService)
    .WaitFor(notificationService);

builder.Build().Run();
