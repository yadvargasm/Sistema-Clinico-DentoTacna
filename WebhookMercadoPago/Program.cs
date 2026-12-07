using Microsoft.Extensions.Hosting;

// Punto de entrada de la Azure Function (modelo "isolated worker").
// No hace falta tocar nada aquí: la lógica está en FuncionWebhook.cs.
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .Build();

host.Run();
