using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

public class FlexibleDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueProviderResult != ValueProviderResult.None)
        {
            string? value = valueProviderResult.FirstValue;
            if (!string.IsNullOrEmpty(value))
            {
                value = value.Replace(',', '.');

                if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
                {
                    bindingContext.Result = ModelBindingResult.Success(result);
                    return Task.CompletedTask;
                }
            }
        }

        return Task.CompletedTask;
    }
}
