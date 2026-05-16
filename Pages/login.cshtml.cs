using Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Threading.Tasks;

namespace Api.Pages
{
    public class LoginModel : PageModel
    {
        [BindProperty]
        public UserLoginModel Input { get; set; }

        private readonly HttpClient _httpClient;

        public LoginModel(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var response = await _httpClient.PostAsJsonAsync("https://localhost:44321/Auth/Login", Input);

            if (response.IsSuccessStatusCode)
            {
                var token = await response.Content.ReadAsStringAsync();
                // 儲存 Token，可使用 Cookie 或 LocalStorage（視前端技術而定）
                return RedirectToPage("/Index");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "登入失敗，請檢查帳號密碼。");
                return Page();
            }
        }
    }
}
