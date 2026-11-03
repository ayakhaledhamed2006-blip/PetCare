using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace PetCare.Controllers;

public class AccountController : AppController
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IVetService _vets;
    private readonly INotificationService _notify;
    private readonly IEmailService _email;
    private readonly ISettingsService _settings;
    private readonly IAuditService _audit;
    private readonly IWebHostEnvironment _env;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IVetService vets,
        INotificationService notify, IEmailService email, ISettingsService settings, IAuditService audit, IWebHostEnvironment env)
    { _users = users; _signIn = signIn; _vets = vets; _notify = notify; _email = email; _settings = settings; _audit = audit; _env = env; }

    // ---------- login / logout ----------
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var current = await _users.GetUserAsync(User);
            if (current != null) return await RedirectToDashboardAsync(current);
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(vm);
        }
        if (user.IsSuspended)
        {
            ModelState.AddModelError("", "This account is suspended." + (string.IsNullOrWhiteSpace(user.SuspensionReason) ? "" : $" Reason: {user.SuspensionReason}"));
            return View(vm);
        }

        var result = await _signIn.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await _audit.LogAsync(user.Id, "Signed in");
            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return LocalRedirect(vm.ReturnUrl);
            return await RedirectToDashboardAsync(user);
        }
        ModelState.AddModelError("", result.IsLockedOut
            ? "Too many failed attempts. Try again in 10 minutes."
            : "Incorrect email or password.");
        return View(vm);
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- registration ----------
    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View();

    [HttpGet, AllowAnonymous]
    public IActionResult RegisterOwner() => View(new RegisterOwnerViewModel());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> RegisterOwner(RegisterOwnerViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email.Trim(), Email = vm.Email.Trim(), FullName = vm.FullName.Trim(),
            PhoneNumber = vm.PhoneNumber.Trim(), EmailConfirmed = true
        };
        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded) return ShowIdentityErrors(result, vm);

        await _users.AddToRoleAsync(user, AppRoles.PetOwner);
        await _audit.LogAsync(user.Id, "Pet owner registered");
        await _notify.NotifyAsync(user.Id, NotificationType.System, "Welcome to PetCare",
            "Add your first pet to start tracking medical records and reminders.", "/Owner/Pets/Create");
        await _signIn.SignInAsync(user, isPersistent: false);
        Success("Account created successfully!");
        return RedirectToAction("Index", "Dashboard", new { area = "Owner" });
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> RegisterVet()
    {
        if (!await _settings.GetBoolAsync(SettingKeys.AllowVetRegistration, true)) return View("VetRegistrationClosed");
        return View(new RegisterVetViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> RegisterVet(RegisterVetViewModel vm)
    {
        if (!await _settings.GetBoolAsync(SettingKeys.AllowVetRegistration, true)) return View("VetRegistrationClosed");
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email.Trim(), Email = vm.Email.Trim(), FullName = vm.FullName.Trim(),
            PhoneNumber = vm.PhoneNumber.Trim(), EmailConfirmed = true
        };
        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded) return ShowIdentityErrors(result, vm);
        await _users.AddToRoleAsync(user, AppRoles.Veterinarian);

        var apply = await _vets.ApplyAsync(user, vm);
        if (!apply.Succeeded)
        {
            await _users.DeleteAsync(user); // roll back: no half-created applicant
            ModelState.AddModelError("", apply.Error ?? "We could not save your application.");
            return View(vm);
        }
        await _signIn.SignInAsync(user, isPersistent: false);
        Success("Your account is under review.");
        return RedirectToAction(nameof(PendingApproval));
    }

    [HttpGet, Authorize(Roles = AppRoles.Veterinarian)]
    public async Task<IActionResult> PendingApproval()
    {
        var profile = await _vets.GetByUserAsync(UserId);
        if (profile == null) return RedirectToAction("Index", "Home");
        if (profile.ApprovalStatus == ApprovalStatus.Approved) return RedirectToAction("Index", "Dashboard", new { area = "Vet" });
        return View(profile);
    }

    [HttpPost, Authorize(Roles = AppRoles.Veterinarian)]
    public async Task<IActionResult> Resubmit(ResubmitViewModel vm)
    {
        if (!ModelState.IsValid) { Failure("Upload all three documents to resubmit."); return RedirectToAction(nameof(PendingApproval)); }
        var r = await _vets.ResubmitAsync(UserId, vm);
        if (r.Succeeded) Success("Application resubmitted. An administrator will review it."); else Failure(r.Error!);
        return RedirectToAction(nameof(PendingApproval));
    }

    // ---------- password recovery ----------
    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await _users.FindByEmailAsync(vm.Email.Trim());
        if (user != null && !user.IsSuspended)
        {
            var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await _users.GeneratePasswordResetTokenAsync(user)));
            var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme)!;
            await _email.SendAsync(user.Email!, "Reset your PetCare password",
                $"<p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p><p>Use this link to choose a new password. It works once.</p><p><a href=\"{link}\">Reset password</a></p><p>If you did not ask for this, ignore this email.</p>");
            if (_env.IsDevelopment()) TempData["DevResetLink"] = link; // dev convenience when SMTP is not configured
        }
        // Same answer whether or not the account exists, so emails cannot be enumerated.
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token)) return BadRequest("The reset link is not valid.");
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await _users.FindByEmailAsync(vm.Email);
        if (user == null) return RedirectToAction(nameof(ResetPasswordConfirmation));
        string rawToken;
        try { rawToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(vm.Token)); }
        catch (FormatException) { ModelState.AddModelError("", "The reset link is not valid."); return View(vm); }

        var result = await _users.ResetPasswordAsync(user, rawToken, vm.Password);
        if (!result.Succeeded) return ShowIdentityErrors(result, vm);
        await _audit.LogAsync(user.Id, "Password reset");
        return RedirectToAction(nameof(ResetPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPasswordConfirmation() => View();

    // ---------- profile ----------
    [HttpGet, Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));
        ViewBag.PasswordForm = new ChangePasswordViewModel();
        return View(new ProfileViewModel { FullName = user.FullName, PhoneNumber = user.PhoneNumber ?? "", Email = user.Email ?? "" });
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Profile(ProfileViewModel vm)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));
        vm.Email = user.Email ?? "";
        if (!ModelState.IsValid) { ViewBag.PasswordForm = new ChangePasswordViewModel(); return View(vm); }
        user.FullName = vm.FullName.Trim(); user.PhoneNumber = vm.PhoneNumber.Trim();
        await _users.UpdateAsync(user);
        Success("Profile updated.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel vm)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));
        if (!ModelState.IsValid)
        {
            ViewBag.PasswordForm = vm;
            return View("Profile", new ProfileViewModel { FullName = user.FullName, PhoneNumber = user.PhoneNumber ?? "", Email = user.Email ?? "" });
        }
        var result = await _users.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            ViewBag.PasswordForm = vm;
            return View("Profile", new ProfileViewModel { FullName = user.FullName, PhoneNumber = user.PhoneNumber ?? "", Email = user.Email ?? "" });
        }
        await _signIn.RefreshSignInAsync(user);
        await _audit.LogAsync(user.Id, "Password changed");
        Success("Password changed.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ---------- helpers ----------
    private IActionResult ShowIdentityErrors<T>(IdentityResult result, T vm)
    {
        foreach (var e in result.Errors)
            ModelState.AddModelError("", e.Code is "DuplicateUserName" or "DuplicateEmail" ? "An account with this email already exists." : e.Description);
        return View(vm);
    }

    private async Task<IActionResult> RedirectToDashboardAsync(ApplicationUser user)
    {
        if (await _users.IsInRoleAsync(user, AppRoles.Admin)) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (await _users.IsInRoleAsync(user, AppRoles.Veterinarian))
        {
            var p = await _vets.GetByUserAsync(user.Id);
            return p is { ApprovalStatus: ApprovalStatus.Approved }
                ? RedirectToAction("Index", "Dashboard", new { area = "Vet" })
                : RedirectToAction(nameof(PendingApproval));
        }
        return RedirectToAction("Index", "Dashboard", new { area = "Owner" });
    }
}
