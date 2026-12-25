
function showPaymentMessage(message) {
    const element = document.getElementById("payment-message");

    if (element) {
        element.innerText = message;
    }
}

async function createPayPalOrder(paymentId, token) {
    const body = new URLSearchParams();

    body.append("paymentId", String(paymentId));
    body.append("__RequestVerificationToken", token);

    const response = await fetch(
        "/UsedListings/CreatePayPalOrder",
        {
            method: "POST",
            body: body
        }
    );

    const result = await response.json();

    if (!response.ok) {
        throw new Error(result.message || "Could not create order.");
    }

    return result.id;
}

async function capturePayPalOrder(paymentId, orderId, token) {
    const body = new URLSearchParams();

    body.append("paymentId", String(paymentId));
    body.append("orderId", orderId);
    body.append("__RequestVerificationToken", token);

    const response = await fetch(
        "/UsedListings/CapturePayPalOrder",
        {
            method: "POST",
            body: body
        }
    );

    const result = await response.json();

    if (!response.ok || !result.success) {
        throw new Error(result.message || "Payment failed.");
    }

    return result;
}

function initializePayPal(paymentId, token) {
    if (!window.paypal) {
        showPaymentMessage("PayPal SDK could not be loaded.");
        return;
    }

    window.paypal.Buttons({

        createOrder: function () {
            showPaymentMessage("Preparing payment...");

            return createPayPalOrder(paymentId, token);
        },

        onApprove: async function (data) {
            try {
                showPaymentMessage("Verifying payment...");

                const result = await capturePayPalOrder(
                    paymentId,
                    data.orderID,
                    token
                );

                showPaymentMessage("Payment successful!");

                window.location.href = result.redirectUrl;

            } catch (error) {
                console.error(error);
                showPaymentMessage("Payment verification failed.");
            }
        },

        onCancel: function () {
            showPaymentMessage("Payment cancelled.");
        },

        onError: function (error) {
            console.error(error);
            showPaymentMessage("Something went wrong.");
        }

    }).render("#paypal-button-container");
}
