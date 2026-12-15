using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace MortgageApi.Services;

public class CurrencyService
{
    private readonly HttpClient _http;

    public CurrencyService(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Возвращает курс валюты к рублю (сколько рублей за 1 единицу валюты).
    /// Источник: официальный XML-сервис ЦБ РФ.
    /// </summary>
    public async Task<decimal> GetRateToRubAsync(string currencyCode)
    {
        // 1. Скачиваем XML байтами
        byte[] bytes = await _http.GetByteArrayAsync(
            "https://www.cbr.ru/scripts/XML_daily.asp");

        // 2. ЦБ отдаёт файл в кодировке windows-1251, которую .NET
        //    по умолчанию не поддерживает (отсюда была ошибка).
        //    Декодируем байты "побайтово" через Latin1:
        //    нужные нам поля (CharCode, Scale, Value) — латиница и цифры,
        //    они прочитаются правильно.
        string xml = Encoding.Latin1.GetString(bytes);

        // 3. Парсим из СТРОКИ: в этом случае объявление encoding
        //    в заголовке XML игнорируется, ошибки кодировки не будет.
        XDocument doc = XDocument.Parse(xml);

        string wanted = currencyCode.Trim().ToUpper();

        // 4. Ищем нужную валюту по коду (USD, EUR...)
        var valute = doc.Descendants("Valute")
            .FirstOrDefault(v =>
                v.Element("CharCode")?.Value.Trim().ToUpper() == wanted);

        if (valute == null)
            throw new Exception($"Валюта {wanted} не найдена в данных ЦБ РФ");

        // 5. Номинал: в новом формате Scale, в старом Nominal
        string nominalText = valute.Element("Scale")?.Value
            ?? valute.Element("Nominal")?.Value
            ?? "1";

        // 6. У ЦБ дробная часть через запятую ("90,1234") — меняем на точку
        string valueText = (valute.Element("Value")?.Value ?? "")
            .Replace(',', '.');

        if (string.IsNullOrEmpty(valueText))
            throw new Exception("ЦБ не вернул значение курса");

        decimal value = decimal.Parse(valueText, CultureInfo.InvariantCulture);
        decimal nominal = decimal.Parse(nominalText, CultureInfo.InvariantCulture);
        if (nominal == 0) nominal = 1;

        // 7. Курс ЦБ указан за номинал (например, за 100 иен) —
        //    делим, чтобы получить цену за 1 единицу
        return Math.Round(value / nominal, 4);
    }
    /// <summary>
    /// Возвращает курсы всех валют к рублю.
    /// </summary>
    public async Task<Dictionary<string, decimal>> GetAllRatesAsync()
    {
        byte[] bytes = await _http.GetByteArrayAsync(
            "https://www.cbr.ru/scripts/XML_daily.asp");

        string xml = Encoding.Latin1.GetString(bytes);
        XDocument doc = XDocument.Parse(xml);

        var rates = new Dictionary<string, decimal>();

        foreach (var valute in doc.Descendants("Valute"))
        {
            string code = valute.Element("CharCode")?.Value.Trim().ToUpper() ?? "";
            if (string.IsNullOrEmpty(code)) continue;

            string nominalText = valute.Element("Scale")?.Value
                ?? valute.Element("Nominal")?.Value
                ?? "1";

            string valueText = (valute.Element("Value")?.Value ?? "")
                .Replace(',', '.');

            if (string.IsNullOrEmpty(valueText)) continue;

            decimal value = decimal.Parse(valueText, CultureInfo.InvariantCulture);
            decimal nominal = decimal.Parse(nominalText, CultureInfo.InvariantCulture);
            if (nominal == 0) nominal = 1;

            rates[code] = Math.Round(value / nominal, 4);
        }

        return rates;
    }
}