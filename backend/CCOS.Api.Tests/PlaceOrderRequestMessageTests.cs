using System.ComponentModel.DataAnnotations;
using System.Reflection;
using CCOS.Shared;

namespace CCOS.Api.Tests;

/// <summary>
/// The order request's "too many" messages read their numbers from the same limits the checks use,
/// so changing a limit can't leave an old number in the message.
/// </summary>
public class PlaceOrderRequestMessageTests
{
    [Fact]
    public void Too_many_lines_message_uses_the_line_limit()
    {
        MaxLengthAttribute linesCheck = ParameterAttribute<MaxLengthAttribute>(typeof(PlaceOrderRequest), "Lines");

        Assert.Equal(PlaceOrderRequest.MaxLines, linesCheck.Length);
        Assert.Equal($"An order can have at most {PlaceOrderRequest.MaxLines} lines.", linesCheck.FormatErrorMessage("Lines"));
    }

    [Fact]
    public void Quantity_message_uses_the_quantity_limit()
    {
        RangeAttribute quantityCheck = ParameterAttribute<RangeAttribute>(typeof(OrderLineRequest), "Quantity");

        Assert.Equal(OrderLineRequest.MaxQuantity, quantityCheck.Maximum);
        Assert.Equal($"Quantity must be from 1 to {OrderLineRequest.MaxQuantity}.", quantityCheck.FormatErrorMessage("Quantity"));
    }

    /// <summary>
    /// Grabs a check off a record's constructor parameter. The checks live on the parameters
    /// (that's where ASP.NET reads them for records), not on the properties.
    /// </summary>
    private static TAttribute ParameterAttribute<TAttribute>(Type recordType, string parameterName)
        where TAttribute : Attribute
    {
        ParameterInfo parameter = recordType.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .First(candidate => candidate.Name == parameterName);

        return parameter.GetCustomAttribute<TAttribute>()
            ?? throw new InvalidOperationException($"{recordType.Name}.{parameterName} has no {typeof(TAttribute).Name}.");
    }
}
