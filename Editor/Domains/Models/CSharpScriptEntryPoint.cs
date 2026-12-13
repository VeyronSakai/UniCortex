namespace UniCortex.Editor.Domains.Models
{
    /// <summary>
    /// The method that /csharp/execute calls in the assembly it receives: public static string UniCortexScript.Run().
    /// </summary>
    public static class CSharpScriptEntryPoint
    {
        /// <summary>
        /// Full name of the class that holds the code, in the global namespace.
        /// </summary>
        public const string TypeName = "UniCortexScript";

        /// <summary>
        /// Name of the public static, parameterless method that runs the code and returns the string it returns.
        /// </summary>
        public const string MethodName = "Run";
    }
}
