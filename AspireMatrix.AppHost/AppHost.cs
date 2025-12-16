using AspireMatrix.Shared;

var builder = DistributedApplication.CreateBuilder(args);

var username = builder.AddParameter("username", secret: true);
var password = builder.AddParameter("password", secret: true);

var postgres = builder.AddPostgres(ResourceNames.Postgres)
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

var authService = builder.AddProject<Projects.AspireMatrix_AuthService>(ResourceNames.Auth)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(authDb)
    .WaitFor(authDb);

var catalogService = builder.AddProject<Projects.AspireMatrix_CatalogService>(ResourceNames.Catalog)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(catalogDb)
    .WaitFor(catalogDb);

var orderService = builder.AddProject<Projects.AspireMatrix_OrderService>(ResourceNames.Orders)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(catalogService)
    .WaitFor(catalogService)
    .WithReference(authService)
    .WaitFor(authService)
    .WithReference(ordersDb)
    .WaitFor(ordersDb);

var paymentService = builder.AddProject<Projects.AspireMatrix_PaymentService>(ResourceNames.Payments)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(paymentsDb)
    .WaitFor(paymentsDb);

var notificationService = builder.AddProject<Projects.AspireMatrix_NotificationService>(ResourceNames.Notifications)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(notificationsDb)
    .WaitFor(notificationsDb);

builder.AddProject<Projects.AspireMatrix_Web>(ResourceNames.Web)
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
