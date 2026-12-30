using System;
using System.Configuration;
using System.Web;

using Microsoft.Owin;
using Microsoft.Owin.Host.SystemWeb;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Owin;
using Sustainsys.Saml2;
using Sustainsys.Saml2.Configuration;
using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Owin;
using Sustainsys.Saml2.WebSso;

[assembly: OwinStartup(typeof(ClaimsLive.Startup))]

namespace ClaimsLive
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {


            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;



            app.SetDefaultSignInAsAuthenticationType("Application");







            app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                AuthenticationType = "Application",
                AuthenticationMode = Microsoft.Owin.Security.AuthenticationMode.Active,
                ExpireTimeSpan = TimeSpan.FromHours(30),
                CookieName = "MyAppAuthCookie",
                SlidingExpiration = true,
                CookieSecure = CookieSecureOption.Always,
                CookieManager = new SystemWebCookieManager(),

                CookieHttpOnly = true,
            });

            // ✅ Read from web.config
            bool enableSaml = false;
            bool.TryParse(ConfigurationManager.AppSettings["EnableSaml"], out enableSaml);

            if (enableSaml)
            {


                var saml2Options = new Saml2AuthenticationOptions(false)
                {
                    SPOptions = new SPOptions
                    {
                        EntityId = new EntityId("https://dbupdateuat.axisb.com/"), //prod  relying party identifier
                        ReturnUrl = new Uri("https://dbupdateuat.axisb.com/login/postlogin"), // prod relying party identifier

                        //EntityId = new EntityId("https://localhost:44300/"), // -- local Relying Party Identifier
                        //ReturnUrl = new Uri("https://localhost:44300/Login/PostLogin"), // -- local Relying Party Identifier

                    },
                    SignInAsAuthenticationType = "Application",
                    AuthenticationType = "Saml2",



                };

                var idp = new IdentityProvider(
                    // new EntityId("http://sts1.axisbank.com/adfs/services/trust"), saml2Options.SPOptions)
                    new EntityId("http://adfsuat.axisb.com/adfs/services/trust"), saml2Options.SPOptions)

                {
                    LoadMetadata = true,
                    // MetadataLocation = "https://sts1.axisbank.com/FederationMetadata/2007-06/FederationMetadata.xml",

                    MetadataLocation = "https://adfsuat.axisb.com/FederationMetadata/2007-06/FederationMetadata.xml",
                    AllowUnsolicitedAuthnResponse = true,

                };

                saml2Options.IdentityProviders.Add(idp);


                app.UseSaml2Authentication(saml2Options);
            }



        }
    }
}

