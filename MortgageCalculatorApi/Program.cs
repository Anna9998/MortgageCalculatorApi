using MortgageApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Настройка Swagger с XML-документацией
builder.Services.AddSwaggerGen(options =>
{
    // Подключаем XML-файл с документацией
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Наши сервисы
builder.Services.AddSingleton<ProgramService>();
builder.Services.AddSingleton<MortgageValidator>();
builder.Services.AddSingleton<MortgageCalculator>();

// Сервис для получения ключевой ставки
builder.Services.AddHttpClient<RateService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// НОВЫЙ: Сервис для конвертации валют
builder.Services.AddHttpClient<CurrencyService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// НОВЫЙ: Сервис для генерации PDF
builder.Services.AddSingleton<PdfReportService>();

var app = builder.Build();

// Swagger UI только в режиме разработки
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();