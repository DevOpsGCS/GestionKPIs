namespace GestionKPIs.Web.Security;

public static class PermissionCodes
{
    public static class Dashboard
    {
        public const string Ver = "DASHBOARD.VER";
    }

    public static class Gerencia
    {
        public const string Listar = "GERENCIA.LISTAR";
        public const string Crear = "GERENCIA.CREAR";
        public const string Editar = "GERENCIA.EDITAR";
        public const string InactivarRestaurar = "GERENCIA.INACTIVAR_RESTAURAR";
    }
}
