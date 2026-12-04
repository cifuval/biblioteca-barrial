using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class CuentaController : Controller
{
    // Sin letras ni números que se confunden (0, O, 1, I).
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    // Bloqueo: 5 intentos fallidos = 15 minutos sin poder intentar.
    private const int MaxIntentos = 5;
    private static readonly TimeSpan TiempoBloqueo = TimeSpan.FromMinutes(15);

    private readonly AppDb db;
    private readonly PasswordHasher<Usuario> hasher = new();

    public CuentaController(AppDb db)
    {
        this.db = db;
    }

    private int IdUsuario => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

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

        var codigo = GenerarCodigo();
        usuario.CodigoRecuperacionHash = hasher.HashPassword(usuario, Normalizar(codigo));

        db.Usuarios.Add(usuario);          // INSERT
        await db.SaveChangesAsync();

        await IniciarSesion(usuario);
        TempData["Codigo"] = codigo;
        return RedirectToAction(nameof(Codigo));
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

        if (usuario is not null && EstaBloqueado(usuario))
        {
            ModelState.AddModelError(string.Empty, MensajeBloqueo(usuario));
            return View(datos);
        }

        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, datos.Clave) == PasswordVerificationResult.Failed)
        {
            if (usuario is not null)
            {
                await RegistrarFallo(usuario);
            }
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos");
            return View(datos);
        }

        await LimpiarFallos(usuario);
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

    // Muestra el código una sola vez.
    [Authorize]
    [HttpGet]
    public IActionResult Codigo()
    {
        var codigo = TempData["Codigo"] as string;
        if (codigo is null)
        {
            return RedirectToAction("Index", "MisLibros");
        }
        return View("Codigo", codigo);
    }

    [Authorize]
    [HttpGet]
    public IActionResult Seguridad()
    {
        return View();
    }

    // UPDATE: genera un código nuevo (el anterior deja de servir).
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NuevoCodigo()
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == IdUsuario);
        if (usuario is null)
        {
            return RedirectToAction(nameof(Ingresar));
        }

        var codigo = GenerarCodigo();
        usuario.CodigoRecuperacionHash = hasher.HashPassword(usuario, Normalizar(codigo));
        await db.SaveChangesAsync();

        TempData["Codigo"] = codigo;
        return RedirectToAction(nameof(Codigo));
    }

    [Authorize]
    [HttpGet]
    public IActionResult CambiarClave()
    {
        return View(new CambiarClaveVista());
    }

    // UPDATE: cambiar la contraseña conociendo la actual.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarClave(CambiarClaveVista datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }

        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == IdUsuario);
        if (usuario is null)
        {
            return RedirectToAction(nameof(Ingresar));
        }

        if (EstaBloqueado(usuario))
        {
            ModelState.AddModelError(string.Empty, MensajeBloqueo(usuario));
            return View(datos);
        }

        if (hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, datos.ClaveActual) == PasswordVerificationResult.Failed)
        {
            await RegistrarFallo(usuario);
            ModelState.AddModelError(nameof(datos.ClaveActual), "La contraseña actual no es correcta");
            return View(datos);
        }

        usuario.ClaveHash = hasher.HashPassword(usuario, datos.ClaveNueva);
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await db.SaveChangesAsync();

        TempData["Mensaje"] = "Tu contraseña se cambió correctamente.";
        return RedirectToAction(nameof(Seguridad));
    }

    [HttpGet]
    public IActionResult Recuperar()
    {
        return View(new RecuperarVista());
    }

    // UPDATE: cambia la contraseña si el código es correcto.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recuperar(RecuperarVista datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }

        var nombreUsuario = datos.NombreUsuario.Trim().ToLower();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

        if (usuario is not null && EstaBloqueado(usuario))
        {
            ModelState.AddModelError(string.Empty, MensajeBloqueo(usuario));
            return View(datos);
        }

        if (usuario is null ||
            usuario.CodigoRecuperacionHash == "" ||
            hasher.VerifyHashedPassword(usuario, usuario.CodigoRecuperacionHash, Normalizar(datos.Codigo)) == PasswordVerificationResult.Failed)
        {
            if (usuario is not null)
            {
                await RegistrarFallo(usuario);
            }
            // Mismo mensaje en todos los casos para no revelar qué usuarios existen.
            ModelState.AddModelError(string.Empty, "Usuario o código incorrectos");
            return View(datos);
        }

        usuario.ClaveHash = hasher.HashPassword(usuario, datos.ClaveNueva);

        var codigoNuevo = GenerarCodigo();
        usuario.CodigoRecuperacionHash = hasher.HashPassword(usuario, Normalizar(codigoNuevo));
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await db.SaveChangesAsync();

        await IniciarSesion(usuario);
        TempData["Codigo"] = codigoNuevo;
        return RedirectToAction(nameof(Codigo));
    }

    private static bool EstaBloqueado(Usuario usuario)
    {
        return usuario.BloqueadoHasta.HasValue && usuario.BloqueadoHasta.Value > DateTime.UtcNow;
    }

    private static string MensajeBloqueo(Usuario usuario)
    {
        var minutos = (int)Math.Ceiling((usuario.BloqueadoHasta!.Value - DateTime.UtcNow).TotalMinutes);
        return $"Demasiados intentos fallidos. Intenta de nuevo en {Math.Max(1, minutos)} minuto(s).";
    }

    private async Task RegistrarFallo(Usuario usuario)
    {
        usuario.IntentosFallidos++;
        if (usuario.IntentosFallidos >= MaxIntentos)
        {
            usuario.BloqueadoHasta = DateTime.UtcNow.Add(TiempoBloqueo);
            usuario.IntentosFallidos = 0;
        }
        await db.SaveChangesAsync();
    }

    private async Task LimpiarFallos(Usuario usuario)
    {
        if (usuario.IntentosFallidos != 0 || usuario.BloqueadoHasta != null)
        {
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
            await db.SaveChangesAsync();
        }
    }

    private async Task IniciarSesion(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre)
        };
        if (usuario.EsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
    }

    private static string GenerarCodigo()
    {
        var letras = new char[12];
        for (var i = 0; i < letras.Length; i++)
        {
            letras[i] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];
        }
        var texto = new string(letras);
        return texto.Substring(0, 4) + "-" + texto.Substring(4, 4) + "-" + texto.Substring(8, 4);
    }

    private static string Normalizar(string codigo)
    {
        return codigo.Replace("-", "").Replace(" ", "").Trim().ToUpperInvariant();
    }
}