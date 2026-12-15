using MortgageApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger + XML-комментарии (ПР5). Включён всегда — работает и на Render,
// чтобы можно было делать скриншоты документации в облаке.
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

// CORS: разрешаем запросы с Netlify (без этого фронтенд не достанется до API)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// Сервисы
builder.Services.AddSingleton<ProgramService>();
builder.Services.AddSingleton<MortgageValidator>();
builder.Services.AddSingleton<MortgageCalculator>();
builder.Services.AddHttpClient<RateService>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHttpClient<CurrencyService>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddSingleton<PdfReportService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();