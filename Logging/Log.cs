namespace Application.Logging
{
    internal static partial class Log
    {
        [LoggerMessage(EventId = 2000, Level = LogLevel.Information, Message = "Accessing account page for user with id: {Id}")]
        public static partial void AccountAccess(ILogger logger, Guid? id);

        [LoggerMessage(EventId = 2001, Level = LogLevel.Warning, Message = "No user found for id: {Id}")]
        public static partial void NoUserFound(ILogger logger, Guid? id);

        [LoggerMessage(EventId = 2002, Level = LogLevel.Information, Message = "Login page requested with returnUrl: {Url}")]
        public static partial void LoginURLRequest(ILogger logger, string? url);

        [LoggerMessage(EventId = 2003, Level = LogLevel.Information, Message = "User already authenticated; redirecting to Home/Index")]
        public static partial void UserAuthenticated(ILogger logger);

        [LoggerMessage(EventId = 2004, Level = LogLevel.Warning, Message = "Invalid login model state for email: {Email}")]
        public static partial void InvalidLoginModelState(ILogger logger, string email);

        [LoggerMessage(EventId = 2005, Level = LogLevel.Information, Message = "Login attempt initiated for email: {Email}")]
        public static partial void LoginAttemptInitiated(ILogger logger, string email);

        [LoggerMessage(EventId = 2006, Level = LogLevel.Warning, Message = "Login attempt failed: No user found with email: {Email}")]
        public static partial void LoginAttemptFailedNoUser(ILogger logger, string email);

        [LoggerMessage(EventId = 2007, Level = LogLevel.Warning, Message = "Login attempt failed: Invalid password for email: {Email}")]
        public static partial void LoginAttemptFailedInvalidPassword(ILogger logger, string email);

        [LoggerMessage(EventId = 2008, Level = LogLevel.Information, Message = "Sending login request for path: {Path}")]
        public static partial void SendingLoginRequest(ILogger logger, string path);

        [LoggerMessage(EventId = 2009, Level = LogLevel.Information, Message = "User {Email} logged in successfully")]
        public static partial void UserLoggedInSuccessfully(ILogger logger, string email);

        [LoggerMessage(EventId = 2010, Level = LogLevel.Information, Message = "Register page requested.")]
        public static partial void RegisterPageRequested(ILogger logger);

        [LoggerMessage(EventId = 2011, Level = LogLevel.Warning, Message = "Invalid registration model state for email: {Email}")]
        public static partial void InvalidRegistrationModelState(ILogger logger, string email);

        [LoggerMessage(EventId = 2012, Level = LogLevel.Information, Message = "Registration attempt for email: {Email}")]
        public static partial void RegistrationAttempt(ILogger logger, string email);

        [LoggerMessage(EventId = 2013, Level = LogLevel.Warning, Message = "Registration failed: User already exists with email: {Email}")]
        public static partial void RegistrationFailedUserExists(ILogger logger, string email);

        [LoggerMessage(EventId = 2014, Level = LogLevel.Information, Message = "User registered successfully with email: {Email}")]
        public static partial void UserRegisteredSuccessfully(ILogger logger, string email);

        [LoggerMessage(EventId = 2015, Level = LogLevel.Information, Message = "User with id {userId} logging out.")]
        public static partial void UserLoggingOut(ILogger logger, Guid? userId);

        [LoggerMessage(EventId = 2016, Level = LogLevel.Information, Message = "User with id {userId} logged out successfully.")]
        public static partial void UserLoggedOutSuccessfully(ILogger logger, Guid? userId);

        [LoggerMessage(EventId = 2017, Level = LogLevel.Information, Message = "Created event with id = {id}")]
        public static partial void CreatedEvent(ILogger logger, Guid? id);

        [LoggerMessage(EventId = 2018, Level = LogLevel.Information, Message = "Found events with search {searchQuery}")]
        public static partial void CreatedEvent(ILogger logger, string? searchQuery);

        [LoggerMessage(EventId = 2019, Level = LogLevel.Information, Message = "Created comment with id {commentId}")]
        public static partial void CreatedComment(ILogger logger, Guid commentId);
    }
}