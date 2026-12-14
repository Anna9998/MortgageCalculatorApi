using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using MortgageApi.Models;

namespace MortgageApi.Services;

public class PdfReportService
{
    /// <summary>
    /// Генерирует PDF-файл с результатами расчёта ипотеки,
    /// полным графиком платежей и (если была конвертация) блоком курса ЦБ.
    /// </summary>
    public byte[] GeneratePdf(PdfReportRequest request, MortgageResult result)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header()
                    .AlignCenter()
                    .Text("Отчёт по ипотеке")
                    .FontSize(20).Bold();

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(5);

                    // --- Блок конвертации: только если ввод был в валюте ---
                    bool wasConverted =
                        !string.IsNullOrEmpty(request.SourceCurrency) &&
                        request.SourceCurrency.ToUpper() != "RUB" &&
                        request.ExchangeRate.HasValue;

                    if (wasConverted)
                    {
                        column.Item().Text("Конвертация валюты (внешний API ЦБ РФ)")
                            .FontSize(14).Bold();
                        column.Item().Text(
                            $"Исходная стоимость: {request.SourceAmount ?? 0:N0} {request.SourceCurrency}");
                        column.Item().Text(
                            $"Исходный взнос: {request.SourceDownPayment ?? 0:N0} {request.SourceCurrency}");
                        column.Item().Text(
                            $"Курс ЦБ РФ: {request.ExchangeRate ?? 1:N4} руб. за 1 {request.SourceCurrency}");
                        column.Item().PaddingBottom(8).Text(
                            $"После конвертации: стоимость {request.PropertyPrice:N2} руб., взнос {request.DownPayment:N2} руб.");
                    }

                    column.Item().Text("Параметры расчёта").FontSize(14).Bold();
                    column.Item().Text($"Стоимость недвижимости: {request.PropertyPrice:N0} руб.");
                    column.Item().Text($"Первоначальный взнос: {request.DownPayment:N0} руб.");
                    column.Item().Text($"Срок: {request.Years} лет");
                    column.Item().Text($"Программа: {ProgramTitle(request.Program)}");
                    column.Item().Text($"Ставка: {result.Rate}%");
                    column.Item().Text($"Тип платежа: {PaymentTitle(request.PaymentType)}");

                    column.Item().PaddingTop(10)
                        .Text("Результаты").FontSize(14).Bold();
                    column.Item().Text($"Сумма кредита: {result.LoanAmount:N0} руб.");
                    column.Item().Text($"Ежемесячный платёж: {result.MonthlyPayment:N2} руб.");
                    column.Item().Text($"Общая сумма выплат: {result.TotalPayment:N2} руб.");
                    column.Item().Text($"Переплата: {result.Overpayment:N2} руб.");

                    column.Item().PaddingTop(10)
                        .Text($"График платежей ({result.Schedule.Count} месяцев)")
                        .FontSize(14).Bold();

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Месяц").Bold();
                            header.Cell().Text("Платёж, руб.").Bold();
                            header.Cell().Text("Проценты, руб.").Bold();
                            header.Cell().Text("Долг, руб.").Bold();
                            header.Cell().Text("Остаток, руб.").Bold();
                        });

                        foreach (var row in result.Schedule)
                        {
                            table.Cell().Text(row.Month.ToString());
                            table.Cell().Text($"{row.Payment:N2}");
                            table.Cell().Text($"{row.Interest:N2}");
                            table.Cell().Text($"{row.Principal:N2}");
                            table.Cell().Text($"{row.Balance:N2}");
                        }
                    });
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span($"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}    Стр. ");
                        text.CurrentPageNumber();
                        text.Span(" из ");
                        text.TotalPages();
                    });
            });
        });

        return document.GeneratePdf();
    }

    /// <summary>Название программы по-русски.</summary>
    private static string ProgramTitle(string program)
    {
        return program?.ToLower() switch
        {
            "family" => "Семейная",
            "it" => "IT-ипотека",
            _ => "Рыночная"
        };
    }

    /// <summary>Название типа платежа по-русски.</summary>
    private static string PaymentTitle(string paymentType)
    {
        return string.Equals(paymentType, "Differentiated",
            StringComparison.OrdinalIgnoreCase)
            ? "Дифференцированный"
            : "Аннуитетный";
    }
}