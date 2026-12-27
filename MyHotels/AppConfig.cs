namespace MyHotels;

// Constantes globais da aplicação (perfis/roles e políticas de autorização).
public static class AppConfig
{
    public const string RoleAdmin = "Administrador";
    public const string RoleFuncionario = "Funcionario";
    public const string RoleCliente = "Cliente";

    public static readonly string[] Roles =
    [
        RoleAdmin,
        RoleFuncionario,
        RoleCliente
    ];
}
