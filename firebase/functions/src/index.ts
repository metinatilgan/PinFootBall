// PinFootball Firebase Functions — receipt validation + entitlement sync.
//
// Two callable endpoints:
//   validateAppleReceipt({ unityReceipt, productId }) -> { entitlements }
//     Parses the Unity IAP receipt wrapper, extracts the iOS payload, calls Apple's
//     /verifyReceipt endpoint (production-then-sandbox fallback), and persists the
//     verified entitlement to Firestore. Coin packs (consumables) are recorded by
//     transaction id so the client can detect replays.
//
//   getEntitlements() -> { entitlements }
//     Returns the player's current entitlement map. Called by the client right after
//     sign-in so cross-device installs immediately reflect the user's purchases.
//
// Required setup:
//   1. `firebase login` and `firebase use --add` to bind this directory to the
//      Firebase project that owns the Auth + Firestore + Functions services.
//   2. Enable Firestore (Native mode) and Cloud Functions in the Firebase Console.
//   3. From `firebase/functions/`: `npm install`, then `npm run deploy`.

import { onCall, HttpsError } from "firebase-functions/v2/https";
import { logger } from "firebase-functions/v2";
import * as admin from "firebase-admin";

admin.initializeApp();
const db = admin.firestore();

const APPLE_PRODUCTION_URL = "https://buy.itunes.apple.com/verifyReceipt";
const APPLE_SANDBOX_URL = "https://sandbox.itunes.apple.com/verifyReceipt";

// Status 21007 means a sandbox receipt was sent to production. Retry against sandbox.
const STATUS_SANDBOX_RECEIPT_SENT_TO_PRODUCTION = 21007;
const STATUS_SUCCESS = 0;

interface ValidateRequest {
  unityReceipt?: string;
  productId?: string;
}

export const validateAppleReceipt = onCall<ValidateRequest>(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Sign in required.");
  }

  const uid = request.auth.uid;
  const { unityReceipt, productId } = request.data ?? {};

  if (!unityReceipt || !productId) {
    throw new HttpsError("invalid-argument", "unityReceipt and productId are required.");
  }

  const payload = extractApplePayload(unityReceipt);
  if (!payload) {
    throw new HttpsError("invalid-argument", "Could not extract Apple payload from Unity receipt.");
  }

  let appleResponse = await callApple(APPLE_PRODUCTION_URL, payload);
  if (appleResponse.status === STATUS_SANDBOX_RECEIPT_SENT_TO_PRODUCTION) {
    appleResponse = await callApple(APPLE_SANDBOX_URL, payload);
  }

  if (appleResponse.status !== STATUS_SUCCESS) {
    logger.warn("Apple verifyReceipt rejected", { uid, productId, status: appleResponse.status });
    throw new HttpsError("permission-denied", `Apple verifyReceipt status=${appleResponse.status}`);
  }

  const inAppPurchases: AppleInApp[] = appleResponse.receipt?.in_app ?? [];
  const match = inAppPurchases.find((entry) => entry.product_id === productId);
  if (!match) {
    throw new HttpsError("not-found", `Product ${productId} not present in receipt.`);
  }

  await persistEntitlement(uid, productId, match);
  const fresh = await readEntitlements(uid);
  return { entitlements: fresh };
});

export const getEntitlements = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Sign in required.");
  }
  const entitlements = await readEntitlements(request.auth.uid);
  return { entitlements };
});

interface AppleInApp {
  product_id: string;
  transaction_id: string;
  original_transaction_id?: string;
  purchase_date_ms?: string;
  quantity?: string;
}

interface AppleVerifyResponse {
  status: number;
  environment?: string;
  receipt?: {
    in_app?: AppleInApp[];
  };
}

interface UnityReceiptWrapper {
  Store?: string;
  TransactionID?: string;
  Payload?: string;
}

function extractApplePayload(unityReceipt: string): string | null {
  try {
    const wrapper = JSON.parse(unityReceipt) as UnityReceiptWrapper;
    if (wrapper.Store !== "AppleAppStore" && wrapper.Store !== "AppleMacAppStore") {
      logger.warn("Non-Apple receipt submitted to validateAppleReceipt", { store: wrapper.Store });
      return null;
    }
    return wrapper.Payload ?? null;
  } catch (err) {
    logger.error("Failed to parse Unity IAP receipt wrapper", err);
    return null;
  }
}

async function callApple(url: string, receiptData: string): Promise<AppleVerifyResponse> {
  const response = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ "receipt-data": receiptData }),
  });
  return (await response.json()) as AppleVerifyResponse;
}

async function persistEntitlement(uid: string, productId: string, purchase: AppleInApp): Promise<void> {
  const isConsumable = productId.startsWith("com.metinatilgan.pinfootball.coins.");
  const docRef = db.collection("entitlements").doc(uid);

  if (isConsumable) {
    // Track each consumable purchase by transaction id so the client can ignore replays.
    const transactionId = purchase.transaction_id;
    const transactionRef = docRef.collection("consumables").doc(transactionId);
    const existing = await transactionRef.get();
    if (existing.exists) {
      logger.info("Duplicate consumable transaction; ignoring credit", { uid, productId, transactionId });
      return;
    }
    await transactionRef.set({
      productId,
      transactionId,
      originalTransactionId: purchase.original_transaction_id ?? transactionId,
      purchaseDateMs: purchase.purchase_date_ms ? Number(purchase.purchase_date_ms) : Date.now(),
      validatedAt: admin.firestore.FieldValue.serverTimestamp(),
    });
    return;
  }

  await docRef.set(
    {
      [productId]: {
        productId,
        transactionId: purchase.transaction_id,
        originalTransactionId: purchase.original_transaction_id ?? purchase.transaction_id,
        purchaseDateMs: purchase.purchase_date_ms ? Number(purchase.purchase_date_ms) : Date.now(),
        validatedAt: admin.firestore.FieldValue.serverTimestamp(),
      },
    },
    { merge: true },
  );
}

async function readEntitlements(uid: string): Promise<Record<string, unknown>> {
  const docRef = db.collection("entitlements").doc(uid);
  const snapshot = await docRef.get();
  return snapshot.exists ? (snapshot.data() as Record<string, unknown>) : {};
}
