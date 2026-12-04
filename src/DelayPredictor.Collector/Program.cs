using DelayPredictor.Collector;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient<EnturClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Entur:BaseUrl"]!);
    client.DefaultRequestHeaders.Add("ET-Client-Name", builder.Configuration["Entur:ClientName"]);
});

builder.Services.AddSingleton(new DelayStore(builder.Configuration.GetConnectionString("Delays")!));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
