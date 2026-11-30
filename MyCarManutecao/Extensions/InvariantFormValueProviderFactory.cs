using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MyCarManutecao.Extensions;


public sealed class InvariantFormValueProviderFactory : IValueProviderFactory
{
    public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
    {
        var request = context.ActionContext.HttpContext.Request;
        if (!request.HasFormContentType) return;

        var form = await request.ReadFormAsync(context.ActionContext.HttpContext.RequestAborted);
        context.ValueProviders.Add(new FormValueProvider(BindingSource.Form, form, CultureInfo.InvariantCulture));
    }
}
