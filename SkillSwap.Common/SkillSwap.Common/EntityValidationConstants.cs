namespace SkillSwap.Common
{
    public static class EntityValidationConstants
    {
        public static class ApplicationUser
        {
            public const int FullNameMaxLength = 100;
            public const int BioMaxLength = 1000;
        }

        public static class Category
        {
            public const int NameMaxLength = 50;
            public const int DescriptionMaxLength = 250;
        }

        public static class Skill
        {
            public const int TitleMinLength = 5;
            public const int TitleMaxLength = 100;

            public const int DescriptionMinLength = 20;
            public const int DescriptionMaxLength = 2000;

            public const int MinCreditCost = 1;
            public const int MaxCreditCost = 100;

            public const int MinDurationMinutes = 1;
            public const int MaxDurationMinutes = 480;

            public const int SearchTermMaxLength = 100;
            public const int MaxSkillsPerPage = 50;
        }

        public static class Booking
        {
            public const int MaxBookingYearsAhead = 1;
        }

        public static class Review
        {
            public const int CommentMaxLength = 1000;
            public const int MinRating = 1;
            public const int MaxRating = 5;
        }

        public static class Notification
        {
            public const int MessageMaxLength = 500;
        }
    }
}