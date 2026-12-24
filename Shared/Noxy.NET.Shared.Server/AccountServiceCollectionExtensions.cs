using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130, S1200
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class AccountServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Sign-up, sign-in, tokens, invites and mail. The product name is what mails call the app. The host registers its own IAccountUnitOfWorkFactory and IRegistrationPolicy.
        /// </summary>
        public void AddAccounts(string productName)
        {
            services.AddOptions<ConfigJwt>().BindConfiguration(ConfigJwt.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigRegistration>().BindConfiguration(ConfigRegistration.SectionName).ValidateDataAnnotations().ValidateOnStart();
            services.AddOptions<ConfigGoogle>().BindConfiguration(ConfigGoogle.SectionName);
            services.AddOptions<ConfigMail>().BindConfiguration(ConfigMail.SectionName).ValidateDataAnnotations().ValidateOnStart();

            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton(new AccountProduct(productName));
            services.AddSingleton<IMailSender, SmtpMailSender>();
            services.AddSingleton<IPasswordHashService, PasswordHashService>();
            services.AddSingleton<ITokenService, TokenService>();
            services.AddSingleton<IInviteCodeService, InviteCodeService>();
            services.AddSingleton<IRegistrationGateService, RegistrationGateService>();
            services.AddSingleton<IGoogleTokenService, GoogleTokenService>();
        }
    }
}
