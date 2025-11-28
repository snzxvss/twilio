using Microsoft.AspNetCore.Mvc;
using Twilio.AspNet.Common;
using Twilio.AspNet.Core;
using Twilio.TwiML;
using Twilio.TwiML.Messaging;

namespace TwilioWhatsApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WhatsAppController : TwilioController
    {
        private readonly ILogger<WhatsAppController> _logger;

        public WhatsAppController(ILogger<WhatsAppController> logger)
        {
            _logger = logger;
        }

        [HttpPost("webhook")]
        public IActionResult ReceiveMessage([FromForm] SmsRequest incomingMessage)
        {
            _logger.LogInformation(
                "Received WhatsApp message from {From}: {Body}",
                incomingMessage.From,
                incomingMessage.Body
            );

            var messagingResponse = new MessagingResponse();
            messagingResponse.Message("hola");

            return TwiML(messagingResponse);
        }
    }
}
