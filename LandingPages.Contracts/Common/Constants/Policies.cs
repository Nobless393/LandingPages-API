namespace LandingPages.Contracts.Common.Constants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Designer = "Designer";
        public const string Agent = "Agent";

        public static readonly string[] All = [Admin, Manager, Designer, Agent];
    }

    public static class Policies
    {
        /// <summary>Solo con la API key (formularios públicos de las landings).</summary>
        public const string ApiKeyOnly = "ApiKeyOnly";

        /// <summary>Usuario logueado de cualquier rol, o la API key. Solo para datos públicos.</summary>
        public const string StaffOrApiKey = "StaffOrApiKey";

        public const string OnlyAdmin = "OnlyAdmin";
        public const string AdminOrManager = "AdminOrManager";

        /// <summary>Quien crea y edita campañas y landings.</summary>
        public const string ContentEditors = "ContentEditors";

        public const string AllRoles = "AllRoles";

        public const string PublicFormsRateLimit = "PublicForms";
    }
}
