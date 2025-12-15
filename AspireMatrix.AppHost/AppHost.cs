using AspireMatrix.Shared;

var builder = DistributedApplication.CreateBuilder(args);

var username = builder.AddParameter("username", secret: true);
var password = builder.AddParameter("password", secret: true);

var postgres = builder.AddPostgres(ResourceNames.Postgres)
    .WithDataVolume()
    .WithPgAdmin();

var testDb = postgres.AddDatabase(ResourceNames.Db.Test);

var messaging = builder.AddRabbitMQ(ResourceNames.RabbitMq, username, password)
    .WithDataVolume()
    .WithManagementPlugin();

var cache = builder.AddRedis(ResourceNames.Redis)
    .WithDataVolume()
    .WithRedisInsight(c => c.WithDataVolume());

var apiService = builder.AddProject<Projects.AspireMatrix_ApiService>(ResourceNames.Api)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging)
    .WithReference(testDb)
    .WaitFor(testDb);

builder.AddProject<Projects.AspireMatrix_Web>(ResourceNames.Web)
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(apiService)
    .WaitFor(apiService)
    .WithReference(messaging)
    .WaitFor(messaging);

builder.Build().Run();
