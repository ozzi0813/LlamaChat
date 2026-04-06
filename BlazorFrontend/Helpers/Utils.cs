namespace BlazorFrontend.Helpers
{
    public static class Utils
    {
        public static string GetInitials(string? firstName, string? lastName)
        {
            var first = firstName?.Length > 0 ? firstName[0] : '?';
            var last = lastName?.Length > 0 ? lastName[0] : '?';

            if (string.IsNullOrEmpty(lastName) && firstName?.Length > 1)
            {
                return firstName.Substring(0, 2).ToUpper();
            }

            return $"{first}{last}".ToUpper().Trim();
        }
    }
}