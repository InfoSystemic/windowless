[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace System.Activities { [Serializable] public class ValidationException : Exception { public ValidationException() { } public ValidationException(string m) : base(m) { } public ValidationException(string m, Exception e) : base(m, e) { } } }
