using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using QLThuVien.DAL.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.ET.TroLyAI;

namespace QLThuVien.BUS.TroLyAI
{
    public class AiChatBUS
    {
        private readonly AiChatTraCuu _traCuu = new AiChatTraCuu();
        private readonly LibraryDAL _dal = new LibraryDAL();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public sealed class AiRequestException : Exception
        {
            internal AiRequestException(string message) : base(message) { }
        }

        public static string LayLoiCauHinh(AiSettings settings)
        {
            if (settings == null || !settings.Enabled)
                return "Đang tra cứu trong ứng dụng. AI online đang tắt.";
            if (string.IsNullOrWhiteSpace(settings.Endpoint) || string.IsNullOrWhiteSpace(settings.Model))
                return "Đang tra cứu trong ứng dụng. AI online chưa được cấu hình.";
            return null;
        }

        public static bool CoTheMo(NguoiDungSession session) =>
            XacThucBUS.LaPhienTroLyAIHienTai(session) && CoQuyenSuDung(session);

        private static bool CoQuyenSuDung(NguoiDungSession session) => session.IsGuest || session.IsReaderPortal
            || session.CoVaiTro("ADMIN") || session.CoQuyen("AI_SU_DUNG");

        public static IEnumerable<string> LayGoiY(NguoiDungSession session)
        {
            return CoTheMo(session) ? GoiYTheoQuyen(session) : Enumerable.Empty<string>();
        }

        private static IEnumerable<string> GoiYTheoQuyen(NguoiDungSession session)
        {
            yield return "Tìm sách về trí tuệ nhân tạo";
            yield return "Sách nào chỉ đọc tại chỗ?";
            yield return "Nếu làm mất sách thì bồi thường thế nào?";

            var prompts = new[]
            {
                (AiChuDe.TaiKhoanCuaToi, "Tài khoản của tôi"),
                (AiChuDe.HoSoCuaToi, "Hồ sơ của tôi"),
                (AiChuDe.TheCuaToi, "Thẻ của tôi hết hạn khi nào?"),
                (AiChuDe.DangMuonCuaToi, "Tôi đang mượn sách nào?"),
                (AiChuDe.LichSuCuaToi, "Lịch sử mượn trả của tôi"),
                (AiChuDe.PhatCuaToi, "Tôi còn phải trả bao nhiêu tiền phạt?"),
                (AiChuDe.Phat, "Độc giả nào đang có khoản phạt chưa thanh toán?"),
                (AiChuDe.BanSach, "Bản sách có sẵn trong kho"),
                (AiChuDe.NhapSach, "Phiếu nhập tháng này"),
                (AiChuDe.NhaCungCap, "Danh sách nhà cung cấp"),
                (AiChuDe.DocGia, "Tra cứu hồ sơ độc giả"),
                (AiChuDe.The, "Thẻ thư viện sắp hết hạn"),
                (AiChuDe.Muon, "Phiếu mượn quá hạn"),
                (AiChuDe.Tra, "Tra cứu sách chờ trả"),
                (AiChuDe.GiaHan, "Kiểm tra điều kiện gia hạn sách"),
                (AiChuDe.BaoCao, "Báo cáo tình trạng kho"),
                (AiChuDe.TaiKhoan, "Tra cứu tài khoản"),
                (AiChuDe.QuyDinhNoiBo, "Quy định nội bộ")
            };
            foreach (var prompt in prompts)
                if (AiChatTraCuu.CoQuyen(session, prompt.Item1)) yield return prompt.Item2;
        }

        public async Task<string> HoiAsync(string question, AiSettings settings, NguoiDungSession session)
        {
            if (string.IsNullOrWhiteSpace(question)) return "Bạn chưa nhập câu hỏi.";
            if (question.Length > 1000) return "Vui lòng nhập câu hỏi tối đa 1.000 ký tự.";

            try
            {
                var q = new AiChatCauHoi(question);
                // Tải lại quyền đang hiệu lực theo danh tính đã xác thực, kể cả khi màn chat mở từ trước.
                var current = await Task.Run(() => LayPhienHienTai(session)).ConfigureAwait(false);
                string result;
                if (q.ChuDe == AiChuDe.SachCongKhai)
                    result = await TraCuuSachCongKhaiAsync(q, settings).ConfigureAwait(false);
                else
                    result = await Task.Run(() => _traCuu.TraLoi(q, current)).ConfigureAwait(false);

                if (!XacThucBUS.LaPhienTroLyAIHienTai(session)) throw new AiRequestException("Phiên đăng nhập đã kết thúc.");
                return result;
            }
            catch (AiRequestException) { throw; }
            catch (Exception ex)
            {
                Trace.TraceError("Tra cứu Trợ lý AI thất bại: " + ex.GetType().Name);
                throw new AiRequestException("Không thể tra cứu dữ liệu lúc này. Vui lòng thử lại.");
            }
        }

        public static Task<string[]> TaiGoiYAsync(NguoiDungSession session)
        {
            return Task.Run(() =>
            {
                try { return GoiYTheoQuyen(LayPhienHienTai(session)).ToArray(); }
                catch (AiRequestException) { return Array.Empty<string>(); }
            });
        }

        private static NguoiDungSession LayPhienHienTai(NguoiDungSession session)
        {
            var current = XacThucBUS.LayPhienTroLyAI(session);
            if (current == null) throw new AiRequestException("Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.");
            if (!CoQuyenSuDung(current)) throw new AiRequestException("Tài khoản của bạn không có quyền sử dụng Trợ lý AI.");
            return current;
        }

        private async Task<string> TraCuuSachCongKhaiAsync(AiChatCauHoi q, AiSettings settings)
        {
            bool taiCho = q.Co("doc tai cho", "khong cho muon ve", "khong the muon ve");
            bool muonVe = q.Co("muon ve") && !taiCho;
            bool coSan = q.Co("co san", "con ban");
            string context = await Task.Run(() => _dal.TaoNguCanhSachCongKhai(q.TuKhoaSach, taiCho, muonVe, coSan))
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(context)) return "Không tìm thấy sách công khai phù hợp.";

            // API chỉ diễn đạt lại kết quả danh mục công khai. Câu hỏi gốc, phiên và lịch sử
            // không đi vào danh sách messages, kể cả khi từ khóa tìm sách có thông tin cá nhân.
            if (LayLoiCauHinh(settings) == null)
            {
                var messages = new List<Dictionary<string, string>>
                {
                    new Dictionary<string, string>
                    {
                        {"role", "system"},
                        {"content", "Trình bày ngắn bằng tiếng Việt các đầu sách công khai, số bản mượn về, số bản chỉ đọc tại chỗ và vị trí có trong dữ liệu. Không suy diễn ngoài dữ liệu.\n\n" + context}
                    },
                    new Dictionary<string, string> { {"role", "user"}, {"content", "Kết quả tra cứu sách công khai gồm những gì?"} }
                };
                var call = await GoiApiAsync(settings, messages, 2000).ConfigureAwait(false);
                if (call.Ok) return call.Text;
            }
            return "**Kết quả tra cứu sách công khai**\n" + context;
        }

        // ===== Gọi dịch vụ AI tương thích OpenAI (api.ai-box.vn, Ollama, LM Studio...) =====
        private sealed class AiCallResult { public bool Ok; public string Text; public string Error; }

        public sealed class AiConnectionResult
        {
            public bool Ok { get; set; }
            public string Message { get; set; }
        }

        /// <summary>Cho phép nhập địa chỉ gốc (https://host/v1) hoặc địa chỉ đầy đủ (.../chat/completions).</summary>
        internal static string NormalizeEndpoint(string endpoint)
        {
            var url = CleanInput(endpoint).Replace(@"https\://", "https://").Replace(@"http\://", "http://").TrimEnd('/');
            if (url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)) return url;
            if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) return url + "/chat/completions";
            return url;
        }

        private static string CleanInput(string value)
        {
            return (value ?? string.Empty).Trim().TrimEnd('\\').TrimEnd();
        }

        private async Task<AiCallResult> GoiApiAsync(AiSettings settings, List<Dictionary<string, string>> messages, int maxTokens)
        {
            Uri endpoint;
            if (!Uri.TryCreate(NormalizeEndpoint(settings.Endpoint), UriKind.Absolute, out endpoint)
                || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
                return new AiCallResult { Error = "Địa chỉ dịch vụ AI phải bắt đầu bằng https:// hoặc http://." };

            var apiKey = CleanInput(settings.ApiKey);
            bool isAiBox = string.Equals(endpoint.Host, "api.ai-box.vn", StringComparison.OrdinalIgnoreCase);
            if (isAiBox && apiKey.Length == 0)
                return new AiCallResult { Error = "Vui lòng nhập khóa API AI Box trong Cấu hình trợ lý AI." };

            // Các tên khóa JSON thuộc hợp đồng API. Tên lớp C# có thể đổi mà vẫn giữ định dạng yêu cầu này.
            var payload = new Dictionary<string, object>
            {
                {"model", CleanInput(settings.Model)},
                {"messages", messages},
                {"temperature", 0.25},
                {"max_tokens", maxTokens}
            };
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var handler = new HttpClientHandler { AllowAutoRedirect = false })
                using (var http = new HttpClient(handler))
                {
                    http.Timeout = TimeSpan.FromSeconds(90);
                    if (apiKey.Length > 0)
                        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                    var resp = await http.PostAsync(endpoint,
                        new StringContent(_json.Serialize(payload), Encoding.UTF8, "application/json")).ConfigureAwait(false);
                    var raw = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        if (resp.StatusCode == HttpStatusCode.Unauthorized && isAiBox)
                            return new AiCallResult { Error = "HTTP 401 - AI Box từ chối khóa API. Hãy kiểm tra khóa đang hoạt động trong AI Box, rồi nhập lại tại Cấu hình trợ lý AI." };

                        return new AiCallResult { Error = "Dịch vụ AI trả HTTP " + (int)resp.StatusCode + "." };
                    }
                    var text = ExtractContent(raw);
                    if (string.IsNullOrWhiteSpace(text)) return new AiCallResult { Error = "dịch vụ AI trả về nội dung rỗng" };
                    return new AiCallResult { Ok = true, Text = text };
                }
            }
            catch (TaskCanceledException)
            {
                return new AiCallResult { Error = "quá thời gian chờ phản hồi (90 giây)" };
            }
            catch (Exception ex)
            {
                Trace.TraceError("AI online lỗi: " + ex.GetType().Name);
                return new AiCallResult { Error = "Không thể kết nối với dịch vụ AI." };
            }
        }

        private string ExtractContent(string raw)
        {
            var root = _json.DeserializeObject(raw) as Dictionary<string, object>;
            var choices = root != null && root.ContainsKey("choices") ? root["choices"] as object[] : null;
            if (choices == null || choices.Length == 0) return null;
            var choice = choices[0] as Dictionary<string, object>;
            var msg = choice != null && choice.ContainsKey("message") ? choice["message"] as Dictionary<string, object> : null;
            if (msg == null || !msg.ContainsKey("content") || msg["content"] == null) return null;
            return StripThinking(Convert.ToString(msg["content"]));
        }

        /// <summary>Model suy luận (Qwen3...) có thể trả kèm phần suy nghĩ trong thẻ think; chỉ giữ câu trả lời.</summary>
        private static string StripThinking(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            text = Regex.Replace(text, @"<think>[\s\S]*?</think>", string.Empty, RegexOptions.IgnoreCase);
            int i = text.IndexOf("</think>", StringComparison.OrdinalIgnoreCase);
            if (i >= 0) text = text.Substring(i + 8);
            return text.Trim();
        }

        /// <summary>Gửi một câu hỏi ngắn để kiểm tra địa chỉ, mô hình và khóa truy cập (dùng ở màn Cấu hình AI).</summary>
        public async Task<AiConnectionResult> KiemTraKetNoiAsync(AiSettings settings)
        {
            if (settings == null || string.IsNullOrWhiteSpace(settings.Endpoint) || string.IsNullOrWhiteSpace(settings.Model))
                return new AiConnectionResult { Message = "Vui lòng nhập địa chỉ dịch vụ và mô hình AI." };
            var messages = new List<Dictionary<string, string>>
            {
                new Dictionary<string, string> { { "role", "user" }, { "content", "Chỉ trả lời đúng một từ: OK" } }
            };
            var call = await GoiApiAsync(settings, messages, 1000).ConfigureAwait(false);
            return call.Ok ? new AiConnectionResult { Ok = true, Message = call.Text } : new AiConnectionResult { Message = call.Error };
        }
    }
}

