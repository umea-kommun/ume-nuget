using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Umea.se.Toolkit.Configuration.Exceptions;

namespace Umea.se.Toolkit.Configuration;

internal static class RequiredConfigurationValidator
{
    public static void Validate(object instance, IConfigurationSection section)
    {
        if (IsNestedObject(instance.GetType()))
        {
            Validate(instance, section, new NullabilityInfoContext());
        }
    }

    private static void Validate(object instance, IConfigurationSection section, NullabilityInfoContext nullability)
    {
        foreach (PropertyInfo property in instance.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            bool isRequired = IsRequired(property, nullability);
            bool isNestedObject = IsNestedObject(property.PropertyType);
            if (!isRequired && !isNestedObject)
            {
                continue;
            }

            IConfigurationSection propertySection = section.GetSection(GetKeyName(property));
            object? value = property.GetValue(instance);

            if (isRequired)
            {
                EnsureConfigured(value, propertySection);
            }

            if (isNestedObject && value is not null)
            {
                Validate(value, propertySection, nullability);
            }
        }
    }

    private static void EnsureConfigured(object? value, IConfigurationSection section)
    {
        if (value is null || !section.Exists())
        {
            throw new ConfigurationNotFoundException(section.Path);
        }

        if (value is string text && string.IsNullOrWhiteSpace(text))
        {
            throw new ConfigurationEmptyException(section.Path);
        }
    }

    private static bool IsRequired(PropertyInfo property, NullabilityInfoContext nullability)
    {
        return property.IsDefined(typeof(RequiredMemberAttribute))
            && nullability.Create(property).ReadState != NullabilityState.Nullable;
    }

    private static bool IsNestedObject(Type type)
    {
        return type.IsClass
            && !typeof(IEnumerable).IsAssignableFrom(type)
            && !TypeDescriptor.GetConverter(type).CanConvertFrom(typeof(string));
    }

    private static string GetKeyName(PropertyInfo property)
    {
        return property.GetCustomAttribute<ConfigurationKeyNameAttribute>()?.Name ?? property.Name;
    }
}
