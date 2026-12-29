(function () {
    // API base: same-origin on https://sddroneproducts.com (the Hostinger Node
    // server proxies /api/* to the .NET backend). Falls back to the local
    // backend port when the page is served directly by ASP.NET (localhost:5570).
    const API_BASE = window.API_BASE ||
        (location.port === '5570' ? 'http://localhost:5570' : location.origin);
    window.API_BASE = API_BASE;

    // Stripe Payment Gateway (publishable key).
    // Loaded at runtime from the backend (GET /api/ApiPayment/stripe/publishable-key)
    // which reads Stripe:PublishableKey (${STRIPE_PUBLISHABLE_KEY} in the env) —
    // no key is hardcoded in this file.
    let STRIPE_PUBLISHABLE_KEY = window.STRIPE_PUBLISHABLE_KEY || '';

    // Expose for the Stripe_Payment view (shared key)
    window.STRIPE_PUBLISHABLE_KEY = STRIPE_PUBLISHABLE_KEY;

    // Fetch the publishable key once (async) so Stripe Elements can be initialised.
    function loadPublishableKey() {
        if (STRIPE_PUBLISHABLE_KEY) return Promise.resolve(STRIPE_PUBLISHABLE_KEY);
        return fetch(API_BASE + '/api/ApiPayment/stripe/publishable-key')
            .then(r => r.ok ? r.json() : null)
            .then(d => {
                if (d && d.publishableKey) {
                    STRIPE_PUBLISHABLE_KEY = d.publishableKey;
                    window.STRIPE_PUBLISHABLE_KEY = STRIPE_PUBLISHABLE_KEY;
                }
                return STRIPE_PUBLISHABLE_KEY;
            })
            .catch(() => STRIPE_PUBLISHABLE_KEY);
    }
    window.loadStripePublishableKey = loadPublishableKey;

    // ---- Payment event bus helpers (emit + listen) ----
    function emitPaymentEvent(type, detail) {
        document.dispatchEvent(new CustomEvent(type, { detail: detail }));
    }
    window.emitPaymentEvent = emitPaymentEvent;

    // Stripe Payment Link (test mode) for the "Drone Product" item.
    // The legacy gateway id pmc_1Tmc9V04qGaW5eU07WptnNge returns HTTP 403 from
    // Stripe — this active link (plink_1Tmcc404qGaW5eU0VRPnGabC) is the one
    // connected to the account's test publishable/secret keys.
    const STRIPE_GATEWAY_ID = 'plink_1Tmcc404qGaW5eU0VRPnGabC';
    const STRIPE_PAYMENT_LINK_URL = 'https://buy.stripe.com/test_9B628jbmjgEEcD53qS8ww00';

    // Hosted Stripe Payment Link for the gateway (test mode)
    function stripePaymentLinkUrl(amount, productName) {
        const params = new URLSearchParams({
            client_reference_id: STRIPE_GATEWAY_ID,
            'metadata[stripe_gateway_id]': STRIPE_GATEWAY_ID
        });
        if (amount) params.set('metadata[amount]', amount);
        if (productName) params.set('metadata[product_name]', productName);
        return STRIPE_PAYMENT_LINK_URL + '?' + params.toString();
    }
    window.STRIPE_PAYMENT_LINK_URL = STRIPE_PAYMENT_LINK_URL;
    window.STRIPE_GATEWAY_ID = STRIPE_GATEWAY_ID;

// Stripe Terminal (in-person readers) is optional — only initialise it when the
// terminal.js SDK has been loaded on the page. Without this guard a missing SDK
// throws ReferenceError and aborts the whole payment.js IIFE (so createSession,
// __onBuyClick and stripePaymentLinkUrl never get exposed).
var terminal = null;
if (typeof StripeTerminal !== 'undefined') {
  terminal = StripeTerminal.create({
    onFetchConnectionToken: fetchConnectionToken,
    onUnexpectedReaderDisconnect: unexpectedDisconnect,
  });
}

function unexpectedDisconnect() {
  // In this function, your app should notify the user that the reader disconnected.
  // You can also include a way to attempt to reconnect to a reader.
  console.log("Disconnected from reader")
}

function fetchConnectionToken() {
  // Do not cache or hardcode the ConnectionToken. The SDK manages the ConnectionToken's lifecycle.
  return fetch('/connection_token', { method: "POST" })
    .then(function(response) {
      return response.json();
    })
    .then(function(data) {
      return data.secret;
    });
}

// Handler for a "Discover readers" button
function discoverReaderHandler() {
  if (!terminal) {
    console.warn('Stripe Terminal SDK not loaded — cannot discover readers.');
    return;
  }
  var config = {simulated: true};
  terminal.discoverReaders(config).then(function(discoverResult) {
    if (discoverResult.error) {
      console.log('Failed to discover: ', discoverResult.error);
    } else if (discoverResult.discoveredReaders.length === 0) {
        console.log('No available readers.');
    } else {
        discoveredReaders = discoverResult.discoveredReaders;
        log('terminal.discoverReaders', discoveredReaders);
    }
  });
}

// Handler for a "Connect Reader" button
function connectReaderHandler(discoveredReaders) {
  if (!terminal) {
    console.warn('Stripe Terminal SDK not loaded — cannot connect reader.');
    return;
  }
  // Just select the first reader here.
  var selectedReader = discoveredReaders[0];
  terminal.connectReader(selectedReader).then(function(connectResult) {
    if (connectResult.error) {
      console.log('Failed to connect: ', connectResult.error);
    } else {
        console.log('Connected to reader: ', connectResult.reader.label);
        log('terminal.connectReader', connectResult)
    }
  });
}

function fetchPaymentIntentClientSecret(amount) {
  const bodyContent = JSON.stringify({ amount: amount });
  return fetch('/create_payment_intent', {
    method: "POST",
    headers: {
      'Content-Type': 'application/json'
    },
    body: bodyContent
  })
  .then(function(response) {
    return response.json();
  })
  .then(function(data) {
    return data.client_secret;
  });
}

function collectPayment(amount) {
  if (!terminal) {
    console.warn('Stripe Terminal SDK not loaded — cannot collect payment.');
    return;
  }
  fetchPaymentIntentClientSecret(amount).then(function(client_secret) {
      // Use test card number to simulate different payment flows within your point of sale application
      terminal.setSimulatorConfiguration({testCardNumber: '4242424242424242'});
      terminal.collectPaymentMethod(client_secret).then(function(result) {
      if (result.error) {
        // Placeholder for handling result.error
      } else {
          log('terminal.collectPaymentMethod', result.paymentIntent);
          terminal.processPayment(result.paymentIntent).then(function(result) {
          if (result.error) {
            console.log(result.error)
          } else if (result.paymentIntent) {
              paymentIntentId = result.paymentIntent.id;
              log('terminal.processPayment', result.paymentIntent);
          }
        });
      }
    });
  });
}

function capture(paymentIntentId) {
  return fetch('/capture_payment_intent', {
    method: "POST",
    headers: {
        'Content-Type': 'application/json'
    },
      body: JSON.stringify({"payment_intent_id": paymentIntentId})
  })
  .then(function(response) {
    return response.json();
  })
  .then(function(data) {
    log('server.capture', data);
  });
}

var discoveredReaders;
var paymentIntentId;

// Stripe Terminal demo buttons only exist on the terminal page — wire them when
// present so the rest of payment.js keeps working on the OrderForm page.
const discoverButton = document.getElementById('discover-button');
if (discoverButton) {
  discoverButton.addEventListener('click', async (event) => {
    discoverReaderHandler();
  });
}

const connectButton = document.getElementById('connect-button');
if (connectButton) {
  connectButton.addEventListener('click', async (event) => {
    connectReaderHandler(discoveredReaders);
  });
}

const collectButton = document.getElementById('collect-button');
if (collectButton) {
  collectButton.addEventListener('click', async (event) => {
    amount = document.getElementById("amount-input").value
    collectPayment(amount);
  });
}

const captureButton = document.getElementById('capture-button');
if (captureButton) {
  captureButton.addEventListener('click', async (event) => {
    capture(paymentIntentId);
  });
}

function log(method, message) {
  var logs = document.getElementById("logs");
  var title = document.createElement("div");
  var log = document.createElement("div");
  var lineCol = document.createElement("div");
  var logCol = document.createElement("div");
  title.classList.add('row');
  title.classList.add('log-title');
  title.textContent = method;
  log.classList.add('row');
  log.classList.add('log');
  var hr = document.createElement("hr");
  var pre = document.createElement("pre");
  var code = document.createElement("code");
  code.textContent = formatJson(JSON.stringify(message, undefined, 2));
  pre.append(code);
  log.append(pre);
  logs.prepend(hr);
  logs.prepend(log);
  logs.prepend(title);
}

function stringLengthOfInt(number) {
  return number.toString().length;
}

function padSpaces(lineNumber, fixedWidth) {
  // Always indent by 2 and then maybe more, based on the width of the line
  // number.
  return " ".repeat(2 + fixedWidth - stringLengthOfInt(lineNumber));
}

function formatJson(message) {
  var lines = message.split('\n');
  var json = "";
  var lineNumberFixedWidth = stringLengthOfInt(lines.length);
  for(var i = 1; i <= lines.length; i += 1) {
    line = i + padSpaces(i, lineNumberFixedWidth) + lines[i-1];
    json = json + line + '\n';
  }
  return json
}

    // Stripe Elements appearance configuration
    const appearance = {
        theme: 'stripe',
        variables: {
            colorPrimary: '#0570de',
            colorBackground: '#ffffff',
            colorText: '#30313d',
            fontFamily: '"Helvetica Neue", Helvetica, sans-serif',
            borderRadius: '4px'
        },
        style: { 
            'border-radius': '6px',
            'set_box-shadow': '0 1px 3px rgba(50, 50, 93, 0.15)',
            'set_border-color': '#d9d9d9',
            'set_background-color': '#f6f9fc'
        },  

        rules: {
            '.Input': {
                borderColor: '#d9d9d9',
                backgroundColor: '#f6f9fc',
                boxShadow: 'inset 0 1px 2px rgba(50, 50, 93, 0.1)'
            },
            '.Input:hover': {
                borderColor: '#b3b3b3',
                backgroundColor: '#f0f0f0'
            },
            '.Input:focus': {
                borderColor: '#0570de',
                boxShadow: '0 0 0 1px #0570de'
            }
        }
    };

    // Initialise Stripe Elements when the payment element container exists
    function initStripeElements(clientSecret) {
        if (typeof Stripe === 'undefined') {
            console.warn('Stripe.js not loaded — skipping Elements initialisation.');
            return;
        }
        // Make sure the publishable key has been loaded from the backend first.
        return loadPublishableKey().then(function () {
            if (!STRIPE_PUBLISHABLE_KEY) {
                console.warn('Stripe publishable key is not configured — skipping Elements initialisation.');
                return;
            }
            try {
                const stripe = Stripe(STRIPE_PUBLISHABLE_KEY);
                const elements = stripe.elements(clientSecret
                    ? { clientSecret: clientSecret, appearance: appearance }
                    : { appearance: appearance });
                const paymentElement = elements.create('payment');
                const container = document.getElementById('payment-element');
                if (container) {
                    paymentElement.mount('#payment-element');
                }
                return elements;
            } catch (err) {
                console.error('Stripe Elements init error', err);
            }
        });
    }

    // Apply appearance variable updates to an existing payment element
    function applyAppearanceUpdates(paymentElement) {
        if (!paymentElement) return;
        const variables = appearance.variables || {};
        for (const [key, value] of Object.entries(variables)) {
            if (typeof value === 'object') {
                for (const [subKey, subValue] of Object.entries(value)) {
                    paymentElement.update({ [key]: { [subKey]: subValue } });
                }
            } else {
                paymentElement.update({ [key]: value });
            }
        }
    }

// Create a payment session by calling the backend API
// The backend returns { sessionId, redirectUrl } where redirectUrl is the hosted
// Stripe Checkout page (or null when Stripe is unreachable).
    async function createSession(payment) {
        try {
            const resp = await fetch(API_BASE + '/api/ApiPayment/create-session', {
                method: 'POST',
                headers: {
                    'Content-Type'  : 'application/json'
                },
                body: JSON.stringify(payment)
            });
            if (!resp.ok) {
                const text = await resp.text();
                throw new Error('Server error: ' + resp.status + ' ' + text);
            }
            return await resp.json();
        } catch (err) {
            console.error('createSession error', err);
            throw err;
        }
    }

    function onBuyClick(e) {
        // Allow normal navigation for ctrl/meta clicks or new tab
        if (e.ctrlKey || e.metaKey || e.shiftKey || e.button === 1) return;
        e.preventDefault();
        const el = e.currentTarget;
        const amount = el.getAttribute('data-amount') || '';
        const name = el.getAttribute('data-name') || '';

        // Primary flow: redirect straight to the Stripe Payment Link gateway
        const stripeUrl = stripePaymentLinkUrl(amount, name);

        // Try to create a backend session first (records the payment intent);
        // fall back to direct Stripe redirect if the API is unreachable.
        const payload = {
            Amount: amount,
            ProductName: name,
            CustomerName: '',
            Email: 'adidas07soch@gmail.com',
            Address: 'Bangalore, India',
            StripeGatewayId: STRIPE_GATEWAY_ID
        };

        createSession(payload)
            .then(json => {
                emitPaymentEvent('payment:success', {
                    message: 'Session created for ' + (payload.ProductName || 'product') + '.',
                    transactionId: json && json.sessionId ? json.sessionId : null
                });
                if (json && json.redirectUrl) {
                    window.location.href = json.redirectUrl;
                    return;
                }
                // No redirectUrl from API — go to the Stripe Payment Link
                window.location.href = stripeUrl;
            })
            .catch((err) => {
                emitPaymentEvent('payment:failure', {
                    message: 'Payment session failed: ' + (err && err.message ? err.message : 'API unreachable') + ' — redirecting to Stripe.'
                });
                // API unavailable — redirect directly to the Stripe Payment Link
                window.location.href = stripeUrl;
            });
    }

    // Expose the handler so dynamically rendered catalogs can re-wire Buy buttons
    window.__onBuyClick = onBuyClick;

    // Expose the session helper so order forms can record payments too
    window.createSession = createSession;

    // Expose the Stripe Payment Link builder as well
    window.stripePaymentLinkUrl = stripePaymentLinkUrl;

    document.addEventListener('DOMContentLoaded', function () {
        // Wire buy buttons
        document.querySelectorAll('.buy-button').forEach(btn => {
            btn.addEventListener('click', onBuyClick);
        });

        // Initialise Stripe Elements if the container is present on this page
        const clientSecret = document.getElementById('client-secret')?.value || '';
        initStripeElements(clientSecret);
    });
})();
