using GenoCare.Application.Sales;
using Xunit;

namespace GenoCare.Application.Tests;

public sealed class SalesPrintTests
{
    [Fact]
    public void RendererProducesA4RtlInvoiceWithTotal()
    {
        var html = SalesInvoiceHtmlRenderer.Render("SO-PRINT", "عميل", [new SalesInvoicePrintLine("صنف", 2, 10, 1, 1)]);
        Assert.Contains("@page", html); Assert.Contains("dir=\"rtl\"", html); Assert.Contains("18", html);
    }
}
