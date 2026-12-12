using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.Handlers
{
    /// <summary>
    /// Parses optional query parameters. Each method returns an error message, or null when the parameter is omitted
    /// or valid; the value is null when the parameter is omitted.
    /// </summary>
    internal static class OptionalQueryParameters
    {
        /// <summary>
        /// Reads an integer parameter.
        /// </summary>
        public static string ParseInt(IRequestContext context, string name, out int? value)
        {
            value = null;
            var param = context.GetQueryParameter(name);
            if (string.IsNullOrEmpty(param))
            {
                return null;
            }

            if (!int.TryParse(param, out var parsed))
            {
                return $"{name} must be an integer (got '{param}').";
            }

            value = parsed;
            return null;
        }

        /// <summary>
        /// Reads an integer parameter that must be 0 or greater, such as a depth or a number of results.
        /// </summary>
        public static string ParseNonNegativeInt(IRequestContext context, string name, out int? value)
        {
            var error = ParseInt(context, name, out value);
            if (error == null && value < 0)
            {
                return $"{name} must be 0 or greater.";
            }

            return error;
        }

        /// <summary>
        /// Reads a boolean parameter: "true" or "false".
        /// </summary>
        public static string ParseBool(IRequestContext context, string name, out bool? value)
        {
            value = null;
            var param = context.GetQueryParameter(name);
            if (string.IsNullOrEmpty(param))
            {
                return null;
            }

            if (!bool.TryParse(param, out var parsed))
            {
                return $"{name} must be true or false (got '{param}').";
            }

            value = parsed;
            return null;
        }
    }
}
