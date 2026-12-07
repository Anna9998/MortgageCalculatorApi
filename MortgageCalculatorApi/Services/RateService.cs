using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace MortgageApi.Services;

public class RateService
{
    private readonly HttpClient _http;

    public RateService(HttpClient http)
    {
        _http = http;
    }

    public async Task<decimal> GetKeyRateAsync()
    {
        string from = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
        string to = DateTime.Today.ToString("yyyy-MM-dd");

        string soap = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <KeyRate xmlns=""http://web.cbr.ru/"">
      <fromDate>{from}</fromDate>
      <ToDate>{to}</ToDate>
    </KeyRate>
  </soap:Body>
</soap:Envelope>";

        var request = new HttpRequestMessage(HttpMethod.Post,
            "https://www.cbr.ru/DailyInfoWebServ/DailyInfo.asmx");
        request.Headers.Add("SOAPAction", "\"http://web.cbr.ru/KeyRate\"");
        request.Content = new StringContent(soap, Encoding.UTF8, "text/xml");

        HttpResponseMessage response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        string responseText = await response.Content.ReadAsStringAsync();
        XDocument doc = XDocument.Parse(responseText);

        // каждая запись ответа - элемент KR с полями DT (дата) и Rate (ставка)
        List<XElement> rows = doc.Descendants()
            .Where(e => e.Name.LocalName == "KR")
            .ToList();

        if (rows.Count == 0)
            throw new Exception("Банк России не вернул данные о ключевой ставке");

        // дата в формате ISO, поэтому строки сортируются как даты
        XElement last = rows
            .OrderByDescending(row => GetValue(row, "DT"))
            .First();

        return decimal.Parse(GetValue(last, "Rate"), CultureInfo.InvariantCulture);
    }

    private static string GetValue(XElement row, string name)
    {
        return row.Elements().First(e => e.Name.LocalName == name).Value;
    }
}