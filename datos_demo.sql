-- Datos de demostración para Biblioteca Barrial.
-- Contraseña de TODOS los usuarios de demo: Barrio2026
-- Se puede ejecutar más de una vez: no duplica usuarios ni libros.

INSERT INTO "Usuarios" ("Nombre", "NombreUsuario", "ClaveHash") VALUES
  ('Brayan', 'brayan', 'AQAAAAIAAYagAAAAEMUgq09lgbSsx8aM8ViIfBcMde9LJXUV1ePeESoBuRPpZHeiQRStYO0ioSCXux4SDQ=='),
  ('Valentina Ríos', 'valentina', 'AQAAAAIAAYagAAAAEDu9QzSeuGbpPUr828nH2gcnfIntS70S+9Exna9qQLKPlwRsQWTtV16ymshYn4a4ig=='),
  ('Camilo Herrera', 'camilo', 'AQAAAAIAAYagAAAAEJFOq0kwuC5Fr1w+8U3iY+ufWbi06BpM756S5BPzxHgXEGElGFJ54naUek/N0I4M1w=='),
  ('Laura Mejía', 'laura', 'AQAAAAIAAYagAAAAEEkwdcxMBZ8SZ3u6tois/yNU7N8cAiCJFw+WBHVlTEDemi6jh26B5DkXWHgq1HOVSQ=='),
  ('Andrés Pérez', 'andres', 'AQAAAAIAAYagAAAAEK1RvgNij9eyH6kJCoo9iOoRl2FL3xCj64WcE4l2kVWsVZN/dMW8GVfQFN6TskuplQ==')
ON CONFLICT ("NombreUsuario") DO NOTHING;

INSERT INTO "Libros" ("Titulo", "Autor", "Disponible", "UsuarioId")
SELECT v.titulo, v.autor, v.disponible, u."Id"
FROM (VALUES
  ('Cien años de soledad', 'Gabriel García Márquez', true, 'brayan'),
  ('El coronel no tiene quien le escriba', 'Gabriel García Márquez', false, 'brayan'),
  ('Pedro Páramo', 'Juan Rulfo', true, 'brayan'),
  ('La vorágine', 'José Eustasio Rivera', true, 'valentina'),
  ('María', 'Jorge Isaacs', true, 'valentina'),
  ('Rayuela', 'Julio Cortázar', false, 'valentina'),
  ('El Principito', 'Antoine de Saint-Exupéry', true, 'camilo'),
  ('Don Quijote de la Mancha', 'Miguel de Cervantes', true, 'camilo'),
  ('Crónica de una muerte anunciada', 'Gabriel García Márquez', false, 'camilo'),
  ('La casa de los espíritus', 'Isabel Allende', true, 'laura'),
  ('Como agua para chocolate', 'Laura Esquivel', false, 'laura'),
  ('Ficciones', 'Jorge Luis Borges', true, 'laura'),
  ('El amor en los tiempos del cólera', 'Gabriel García Márquez', true, 'andres'),
  ('Veinte poemas de amor y una canción desesperada', 'Pablo Neruda', true, 'andres'),
  ('El túnel', 'Ernesto Sábato', true, 'andres')
) AS v(titulo, autor, disponible, usuario)
JOIN "Usuarios" u ON u."NombreUsuario" = v.usuario
WHERE NOT EXISTS (
  SELECT 1 FROM "Libros" l WHERE l."Titulo" = v.titulo AND l."UsuarioId" = u."Id"
);

SELECT u."NombreUsuario", u."Nombre", COUNT(l."Id") AS libros
FROM "Usuarios" u LEFT JOIN "Libros" l ON l."UsuarioId" = u."Id"
GROUP BY u."Id" ORDER BY u."Id";
