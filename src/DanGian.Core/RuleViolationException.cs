using System;

namespace DanGian.Core
{
    /// <summary>Nước đi / thao tác không hợp lệ theo luật. Server trả lỗi này về client và không đổi trạng thái.</summary>
    public sealed class RuleViolationException : InvalidOperationException
    {
        public RuleViolationException(string message) : base(message) { }
    }
}
