// Cho phép dùng thuộc tính `init` (C# 9) khi build cho netstandard2.1 / Unity.
// .NET 5 trở lên đã có sẵn kiểu này nên không khai báo lại.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif
