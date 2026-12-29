using System;
using System.Collections.Generic;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Stripe;
using Stripe.Terminal;

namespace StripeExample
{
  public class Program
  {
    public static void Main(string[] args)
    {
      WebHost.CreateDefaultBuilder(args)
        .UseUrls("http://0.0.0.0:4242")
        .UseWebRoot("public")
        .UseStartup<Startup>()
        .Build()
        .Run();
    }

  private static Location createLocation(){
    var options = new LocationCreateOptions
    {
      DisplayName = "HQ",
      Address = new AddressOptions
      {
        Line1 = "1234 Victoria Street",
        City = "Melbourne",
        State = "Victoria",
        Country = "AU",
        PostalCode = "3000",
      },
    };

    // Don't put any keys in code. See https://docs.stripe.com/keys-best-practices.
    var client = new StripeClient(Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY"));
    var location = client.V1.Terminal.Locations.Create(options);

    return location;
  }
  }

  public class Startup
  {
    public void ConfigureServices(IServiceCollection services)
    {
      services.AddMvc().AddNewtonsoftJson();
      // This is your test secret API key.
      // Don't put any keys in code. See https://docs.stripe.com/keys-best-practices.
      services.AddSingleton(new StripeClient(Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY")));
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
      if (env.IsDevelopment()) app.UseDeveloperExceptionPage();
      app.UseRouting();
      app.UseDefaultFiles();
      app.UseStaticFiles();
      app.UseEndpoints(endpoints => endpoints.MapControllers());
    }
  }

  // The ConnectionToken's secret lets you connect to any Stripe Terminal reader
  // and take payments with your Stripe account.
  // Be sure to authenticate the endpoint for creating connection tokens.
  [Route("connection_token")]
  [ApiController]
  public class ConnectionTokenApiController : Controller
  {
    private readonly StripeClient _client;

    public ConnectionTokenApiController(StripeClient client)
    {
      _client = client;
    }

    [HttpPost]
    public ActionResult Post()
    {
      var options = new ConnectionTokenCreateOptions{};
      var connectionToken = _client.V1.Terminal.ConnectionTokens.Create(options);

      return Json(new {secret = connectionToken.Secret});
    }
  }



  [Route("create_payment_intent")]
  [ApiController]
  public class PaymentIntentApiController : Controller
  {
    private readonly StripeClient _client;

    public PaymentIntentApiController(StripeClient client)
    {
      _client = client;
    }

    [HttpPost]
    public ActionResult Post(PaymentIntentCreateRequest request)
    {
      // For Terminal payments, the 'allowed_payment_method_types' parameter must include
      // 'card_present'.
      // To automatically capture funds when a charge is authorized,
      // set `capture_method` to `automatic`.
      var options = new PaymentIntentCreateOptions
      {
          Amount = long.Parse(request.Amount),
          Currency = "aud",
          AllowedPaymentMethodTypes = new List<string>
          {
            "card_present",
          },
          CaptureMethod = "automatic",
          PaymentMethodOptions = new PaymentIntentPaymentMethodOptionsOptions
          {
              CardPresent = new PaymentIntentPaymentMethodOptionsCardPresentOptions
              {
                  CaptureMethod = "manual_preferred"
              }
          }
      };
      var intent = _client.V1.PaymentIntents.Create(options);

      return Json(intent);
    }

    public class PaymentIntentCreateRequest
    {
      [JsonProperty("amount")]
      public string Amount { get; set; }
    }
  }



  [Route("capture_payment_intent")]
  [ApiController]
  public class CapturePaymentIntentApiController : Controller
  {
    private readonly StripeClient _client;

    public CapturePaymentIntentApiController(StripeClient client)
    {
      _client = client;
    }

    [HttpPost]
    public ActionResult Post(PaymentIntentCaptureRequest request)
    {
      var intent = _client.V1.PaymentIntents.Capture(request.PaymentIntentId, null);
      return Json(intent);
    }

    public class PaymentIntentCaptureRequest
    {
      [JsonProperty("payment_intent_id")]
      public string PaymentIntentId { get; set; }
    }
  }
}