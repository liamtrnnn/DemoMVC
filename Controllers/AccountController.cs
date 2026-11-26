using System.Text;
using DemoMVC.Models;
using DemoMVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace DemoMVC.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IAppEmailSender _emailSender;
    private readonly IWebHostEnvironment _environment;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IAppEmailSender emailSender,
        IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailSender = emailSender;
        _environment = environment;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var result = await _signInManager.PasswordSignInAsync(
            input.Email, input.Password, input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
            return Url.IsLocalUrl(input.ReturnUrl)
                ? LocalRedirect(input.ReturnUrl!)
                : RedirectToAction("Index", "Home");
        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Tài khoản tạm khóa do đăng nhập sai nhiều lần.");
        else if (result.IsNotAllowed)
        {
            input.NeedsEmailConfirmation = true;
            ModelState.AddModelError(string.Empty, "Email chưa được xác thực.");
        }
        else
            ModelState.AddModelError(string.Empty, "Email, mật khẩu không đúng hoặc email chưa được xác thực.");
        return View(input);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = new IdentityUser { UserName = input.Email, Email = input.Email };
        var result = await _userManager.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(input);
        }
        var roleResult = await _userManager.AddToRoleAsync(user, "NguoiDung");
        if (!roleResult.Succeeded)
        {
            var deleteResult = await _userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
                throw new InvalidOperationException("Không thể gán role hoặc dọn tài khoản đăng ký lỗi.");
            AddIdentityErrors(roleResult);
            return View(input);
        }

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme)
            ?? throw new InvalidOperationException("Không thể tạo liên kết xác thực email.");
        await _emailSender.SendAsync(user.Email!, "Xác thực tài khoản QuanLySinhVien",
            $"<p>Xin chào,</p><p>Vui lòng <a href=\"{link}\">xác thực địa chỉ email</a> để kích hoạt tài khoản.</p>");
        return View("Message", new MessageViewModel
        {
            Title = "Kiểm tra email",
            Message = "Tài khoản đã được tạo. Hãy mở email xác thực trước khi đăng nhập.",
            ConfirmationUrl = _environment.IsDevelopment() ? link : null
        });
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string userId, string code)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code)) return BadRequest();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound();
        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return BadRequest("Mã xác thực email không hợp lệ.");
        }
        var result = await _userManager.ConfirmEmailAsync(user, token);
        return View("Message", new MessageViewModel
        {
            Title = result.Succeeded ? "Email đã xác thực" : "Không thể xác thực",
            Message = result.Succeeded ? "Tài khoản đã sẵn sàng. Bạn có thể đăng nhập." : "Liên kết xác thực không hợp lệ hoặc đã hết hạn."
        });
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new EmailViewModel());

    [HttpGet, AllowAnonymous]
    public IActionResult ResendConfirmation(string? email) =>
        View(new EmailViewModel { Email = email ?? string.Empty });

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> ResendConfirmation(EmailViewModel input)
    {
        if (!ModelState.IsValid) return View(input);

        var user = await _userManager.FindByEmailAsync(input.Email);
        string? confirmationUrl = null;
        if (user is not null && !await _userManager.IsEmailConfirmedAsync(user))
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme);
            if (link is not null)
            {
                await _emailSender.SendAsync(user.Email!, "Xác thực tài khoản QuanLySinhVien",
                    $"<p>Xin chào,</p><p>Vui lòng <a href=\"{link}\">xác thực địa chỉ email</a> để kích hoạt tài khoản.</p>");
                if (_environment.IsDevelopment())
                    confirmationUrl = link;
            }
        }

        return View("Message", new MessageViewModel
        {
            Title = "Kiểm tra email",
            Message = "Nếu tài khoản tồn tại và chưa xác thực, email xác thực đã được gửi.",
            ConfirmationUrl = confirmationUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(EmailViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await _userManager.FindByEmailAsync(input.Email);
        if (user is not null && await _userManager.IsEmailConfirmedAsync(user))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ResetPassword), "Account", new { email = input.Email, code }, Request.Scheme)
                ?? throw new InvalidOperationException("Không thể tạo liên kết đặt lại mật khẩu.");
            await _emailSender.SendAsync(input.Email, "Đặt lại mật khẩu QuanLySinhVien",
                $"<p>Yêu cầu đặt lại mật khẩu đã được ghi nhận.</p><p><a href=\"{link}\">Đặt lại mật khẩu</a></p>");
        }
        return View("Message", new MessageViewModel
        {
            Title = "Kiểm tra email",
            Message = "Nếu email tồn tại và đã xác thực, hướng dẫn đặt lại mật khẩu sẽ được gửi."
        });
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? BadRequest("Thiếu mã đặt lại mật khẩu.")
            : View(new ResetPasswordViewModel { Email = email ?? string.Empty, Code = code });

    [HttpPost, ValidateAntiForgeryToken, AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(input.Code!));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, "Liên kết đặt lại mật khẩu không hợp lệ.");
            return View(input);
        }
        var user = await _userManager.FindByEmailAsync(input.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Không thể đặt lại mật khẩu bằng liên kết này.");
            return View(input);
        }
        var result = await _userManager.ResetPasswordAsync(user, token, input.Password);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(input);
        }
        return View("Message", new MessageViewModel
        {
            Title = "Đã đổi mật khẩu",
            Message = "Mật khẩu mới đã được lưu. Bạn có thể đăng nhập."
        });
    }

    [Authorize, HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        var result = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(input);
        }
        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Đã đổi mật khẩu.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
