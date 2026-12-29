// Simple TypeScript source for payment integration
interface ClientPaymentPayload {
    Amount: string | number;
    ProductName: string;
    CustomerName?: string;
    Email?: string;
    Address?: string;
}

interface SessionResponse {
    sessionId: string;
    redirectUrl?: string | null;
}

const API_BASE = 'http://localhost:5200';

async function createSession(payment: ClientPaymentPayload): Promise<SessionResponse> {
    const resp = await fetch(API_BASE + '/api/payment/create-session', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payment)
    });
    if (!resp.ok) throw new Error('Failed to create session');
    return resp.json();
}

function onBuyClick(e: MouseEvent) {
    const target = e.currentTarget as HTMLElement;
    if (!target) return;
    // allow new tab / modifier clicks
    if ((e as any).ctrlKey || (e as any).metaKey || (e as any).shiftKey || (e as any).button === 1) return;
    e.preventDefault();
    const amount = target.getAttribute('data-amount') || '';
    const name = target.getAttribute('data-name') || '';
    const payload: ClientPaymentPayload = {
        Amount: amount,
        ProductName: name,
        CustomerName: '',
        Email: '',
        Address: ''
    };
    createSession(payload)
        .then(json => {
            if (json && json.redirectUrl) {
                window.location.href = json.redirectUrl as string;
                return;
            }
            window.location.href = `/Payment?amount=${encodeURIComponent(String(amount))}&productName=${encodeURIComponent(name)}`;
        })
        .catch(err => {
            console.error(err);
            alert('Failed to start payment flow.');
        });
}

document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('.buy-button').forEach(btn => {
        btn.addEventListener('click', onBuyClick as EventListener);
    });
});
