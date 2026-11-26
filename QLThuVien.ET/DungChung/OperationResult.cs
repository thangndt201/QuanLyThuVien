namespace QLThuVien.ET.DungChung
{
    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Code { get; set; }

        public static OperationResult Ok(string message) { return new OperationResult { Success = true, Message = message }; }
        public static OperationResult Fail(string message, string code = null) { return new OperationResult { Success = false, Message = message, Code = code }; }
    }
}
