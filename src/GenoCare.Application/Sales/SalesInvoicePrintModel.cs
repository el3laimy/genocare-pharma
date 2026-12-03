namespace GenoCare.Application.Sales;

public sealed record SalesInvoicePrintLine(string ProductName, int Quantity, decimal UnitPrice, decimal Discount, int BonusQuantity)
{
    public decimal Total => (UnitPrice - Discount) * Quantity;
}

public static class SalesInvoiceHtmlRenderer
{
    public static string Render(string reference, string customerName, IReadOnlyList<SalesInvoicePrintLine> lines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference); ArgumentException.ThrowIfNullOrWhiteSpace(customerName); ArgumentNullException.ThrowIfNull(lines);
        var rows = string.Join("", lines.Select(line => $"<tr><td>{System.Net.WebUtility.HtmlEncode(line.ProductName)}</td><td>{line.Quantity}</td><td>{line.UnitPrice:0.##}</td><td>{line.Discount:0.##}</td><td>{line.BonusQuantity}</td><td>{line.Total:0.##}</td></tr>"));
        var total = lines.Sum(x => x.Total);
        return $"<!doctype html><html dir=\"rtl\"><head><meta charset=\"utf-8\"><style>@page{{size:A4;margin:18mm}}body{{font-family:Segoe UI,Arial}}table{{width:100%;border-collapse:collapse}}th,td{{border:1px solid #555;padding:6px;text-align:right}}h1{{text-align:center}}.total{{font-size:18px;font-weight:bold;margin-top:16px}}</style></head><body><h1>فاتورة مبيعات</h1><p>المرجع: {System.Net.WebUtility.HtmlEncode(reference)}</p><p>العميل: {System.Net.WebUtility.HtmlEncode(customerName)}</p><table><thead><tr><th>الصنف</th><th>الكمية</th><th>السعر</th><th>الخصم</th><th>البونص</th><th>الإجمالي</th></tr></thead><tbody>{rows}</tbody></table><p class=\"total\">الإجمالي: {total:0.##}</p></body></html>";
    }
}
