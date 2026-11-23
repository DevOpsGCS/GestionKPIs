namespace GestionKPIs.Web.Security;

public static class PermissionCodes
{
    public static class Dashboard { public const string Ver = "DASHBOARD.VER"; }
    public static class Gerencia
    {
        public const string Listar = "GERENCIA.LISTAR";
        public const string Crear = "GERENCIA.CREAR";
        public const string Editar = "GERENCIA.EDITAR";
        public const string InactivarRestaurar = "GERENCIA.INACTIVAR_RESTAURAR";
    }
    public static class Area
    {
        public const string Listar = "AREA.LISTAR";
        public const string Crear = "AREA.CREAR";
        public const string Editar = "AREA.EDITAR";
        public const string InactivarRestaurar = "AREA.INACTIVAR_RESTAURAR";
    }
    public static class Empleado
    {
        public const string Listar = "EMPLEADO.LISTAR";
        public const string Crear = "EMPLEADO.CREAR";
        public const string Editar = "EMPLEADO.EDITAR";
        public const string InactivarRestaurar = "EMPLEADO.INACTIVAR_RESTAURAR";
    }
    public static class NivelOrganizacional
    {
        public const string Listar = "NIVEL_ORG.LISTAR";
        public const string Crear = "NIVEL_ORG.CREAR";
        public const string Editar = "NIVEL_ORG.EDITAR";
        public const string InactivarRestaurar = "NIVEL_ORG.INACTIVAR_RESTAURAR";
    }
    public static class ObjetivoOrganizacional
    {
        public const string Listar = "OBJETIVO_ORG.LISTAR";
        public const string Crear = "OBJETIVO_ORG.CREAR";
        public const string Editar = "OBJETIVO_ORG.EDITAR";
        public const string InactivarRestaurar = "OBJETIVO_ORG.INACTIVAR_RESTAURAR";
    }
    public static class Perspectiva
    {
        public const string Listar = "PERSPECTIVA.LISTAR";
        public const string Crear = "PERSPECTIVA.CREAR";
        public const string Editar = "PERSPECTIVA.EDITAR";
        public const string InactivarRestaurar = "PERSPECTIVA.INACTIVAR_RESTAURAR";
    }
    public static class ObjetivoEstrategico
    {
        public const string Listar = ObjetivoOrganizacional.Listar;
        public const string Crear = ObjetivoOrganizacional.Crear;
        public const string Editar = ObjetivoOrganizacional.Editar;
        public const string InactivarRestaurar = ObjetivoOrganizacional.InactivarRestaurar;
    }
    public static class Kpi
    {
        public const string Listar = "KPI.LISTAR";
        public const string Crear = "KPI.CREAR";
        public const string Editar = "KPI.EDITAR";
        public const string InactivarRestaurar = "KPI.INACTIVAR_RESTAURAR";
        public const string ConfigurarSujetos = "KPI.CONFIGURAR_SUJETOS";
        public const string Asignar = "KPI.ASIGNAR";
    }
    public static class Metodo { public const string Listar = "METODO.LISTAR"; public const string Configurar = "METODO.CONFIGURAR"; }
    public static class Meta { public const string Listar = "META.LISTAR"; public const string Configurar = "META.CONFIGURAR"; }
    public static class Componente
    {
        public const string Listar = "COMPONENTE.LISTAR";
        public const string Crear = "COMPONENTE.CREAR";
        public const string Editar = "COMPONENTE.EDITAR";
        public const string InactivarRestaurar = "COMPONENTE.INACTIVAR_RESTAURAR";
    }
    public static class Esquema { public const string Listar = "ESQUEMA.LISTAR"; public const string Configurar = "ESQUEMA.CONFIGURAR"; }
    public static class Perfil { public const string Listar = "PERFIL.LISTAR"; public const string Configurar = "PERFIL.CONFIGURAR"; }
    public static class Periodo { public const string Listar = "PERIODO.LISTAR"; public const string Administrar = "PERIODO.ADMINISTRAR"; }
    public static class Resultado
    {
        public const string Listar = "RESULTADO.LISTAR";
        public const string Capturar = "RESULTADO.CAPTURAR";
        public const string Editar = "RESULTADO.EDITAR";
        public const string Enviar = "RESULTADO.ENVIAR";
        public const string Aprobar = "RESULTADO.APROBAR";
        public const string Devolver = "RESULTADO.DEVOLVER";
        public const string Reabrir = "RESULTADO.REABRIR";
    }
    public static class Evidencia { public const string Ver = "EVIDENCIA.VER"; public const string Subir = "EVIDENCIA.SUBIR"; public const string Inactivar = "EVIDENCIA.INACTIVAR"; }
    public static class Rol
    {
        public const string Listar = "ROL.LISTAR";
        public const string Crear = "ROL.CREAR";
        public const string Editar = "ROL.EDITAR";
        public const string InactivarRestaurar = "ROL.INACTIVAR_RESTAURAR";
    }
    public static class Permiso
    {
        public const string Listar = "PERMISO.LISTAR";
    }
    public static class Usuario
    {
        public const string Listar = "USUARIO.LISTAR";
        public const string Crear = "USUARIO.CREAR";
        public const string Editar = "USUARIO.EDITAR";
        public const string InactivarRestaurar = "USUARIO.INACTIVAR_RESTAURAR";
        public const string Alcances = "USUARIO.ALCANCES";
    }
    public static class Auditoria { public const string Ver = "AUDITORIA.VER"; }
}
