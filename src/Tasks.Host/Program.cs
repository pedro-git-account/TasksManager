Console.WriteLine("Se você rodou um dotnet run e apareceu essa mensagem, o projeto compila.");

/*
builder.Services.AddSerilog((services, lc) => lc
   .ReadFrom.Configuration(builder.Configuration)
   .Enrich.FromLogContext()
   .WriteTo.Console());
 */