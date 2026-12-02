using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class CuentaController : Controller
{
    private readonly AppDb db;
    private readonly PasswordHasher<Usuario> hasher = new();

    public CuentaController(AppDb db)
    {
        this.db = db;
    }

    [HttpGet]
    public IActionResult Registro()
    {
        return View(new RegistroVista());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroVista datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }

        var nombreUsuario = datos.NombreUsuario.Trim().ToLower();
        if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario))
        {
            ModelState.AddModelError(nameof(datos.NombreUsuario), "Ese usuario ya existe");
            return View(datos);
        }

        var usuario = new Usuario
        {
            Nombre = datos.Nombre.Trim(),
            NombreUsuario = nombreUsuario
        };
        usuario.ClaveHash = hasher.HashPassword(usuario, datos.Clave);

        db.Usuarios.Add(usuario);          // INSERT
        await db.SaveChangesAsync();

        await IniciarSesion(usuario);
        return RedirectToAction("Index", "MisLibros");
    }

    [HttpGet]
    public IActionResult Ingresar(string? volver)
    {
        return View(new IngresoVista { Volver = volver });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ingresar(IngresoVista datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }

        var nombreUsuario = datos.NombreUsuario.Trim().ToLower();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);   // SELECT

        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, datos.Clave) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos");
            return View(datos);
        }

        await IniciarSesion(usuario);

        if (!string.IsNullOrEmpty(datos.Volver) && Url.IsLocalUrl(datos.Volver))
        {
            return LocalRedirect(datos.Volver);
        }
        return RedirectToAction("Index", "MisLibros");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Libros");
    }

    private async Task IniciarSesion(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre)
        };
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
    }
}