namespace EcoLink.Constants;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string BranchAdmin = "BranchAdmin";         
    public const string BranchEmployee = "BranchEmployee";
    public const string Factory = "Factory";
    public const string Driver = "Driver";

    public static readonly string[] All = { Admin,BranchAdmin, BranchEmployee, Factory, Driver };
}