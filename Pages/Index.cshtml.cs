using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json;
using System.IO;
using System.Threading.Tasks;
using WebShortLink;

public class IndexModel : PageModel
{
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string ImageUrl { get; private set; }
    public string RedirectUrl { get; private set; }

    public async Task<IActionResult> OnGetAsync(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            List<string> lstCode = await RedisHelper.GetAllKeysFromRedisAsync(14);
            code = Utils.GetRandomCode(lstCode);
        }

        // Lấy dữ liệu từ Redis sử dụng code
        string headerJson = await RedisHelper.GetDataFromRedisAsync(14, $"{code}");
        HeaderInfo headerInfo = null;

        if (!string.IsNullOrEmpty(headerJson))
        {
            headerInfo = JsonConvert.DeserializeObject<HeaderInfo>(headerJson);
        }

        // Nếu không tìm thấy, chọn ngẫu nhiên hoặc lấy từ file notfound.txt
        if (headerInfo == null)
        {
            List<string> lstCode = await RedisHelper.GetAllKeysFromRedisAsync(14);
            code = Utils.GetRandomCode(lstCode);
            headerJson = await RedisHelper.GetDataFromRedisAsync(14, $"{code}");

            if (!string.IsNullOrEmpty(headerJson))
            {
                headerInfo = JsonConvert.DeserializeObject<HeaderInfo>(headerJson);
            }

            // Nếu vẫn không tìm thấy, đọc thông tin từ file notfound.txt
            if (headerInfo == null)
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notfound.txt");
                if (System.IO.File.Exists(filePath))
                {
                    string notFoundJson = System.IO.File.ReadAllText(filePath);
                    headerInfo = JsonConvert.DeserializeObject<HeaderInfo>(notFoundJson);
                    if (headerInfo != null)
                    {
                        Title = headerInfo.Title;
                        Description = headerInfo.Description;
                        ImageUrl = headerInfo.ImageUrl;
                        RedirectUrl = headerInfo.RedirectUrl;

                        return Redirect(RedirectUrl);
                    }
                }
                return NotFound(); // Nếu file không tồn tại hoặc không có thông tin hợp lệ
            }
        }

        // Gán các giá trị từ Redis vào model
        Title = headerInfo.Title;
        Description = headerInfo.Description;
        ImageUrl = headerInfo.ImageUrl;
        RedirectUrl = headerInfo.RedirectUrl;

        // Thực hiện chuyển hướng
        return Redirect(RedirectUrl);
    }
}
