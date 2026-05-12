#!/usr/bin/env node
/**
 * Mints a Firebase Auth custom token for the CI smoke test.
 *
 * Usage:
 *   GOOGLE_APPLICATION_CREDENTIALS=/path/to/service-account.json \
 *     node Tools/mint-custom-token.js [uid]
 *
 * If [uid] is omitted, defaults to "pinfootball-ci-smoke".
 * The minted token is written to stdout (no trailing newline) so it can be
 * piped directly into FIREBASE_AUTH_CUSTOM_TOKEN.
 *
 * Prerequisite: `npm install --no-save firebase-admin` (or have firebase-admin
 * resolvable from NODE_PATH). The script does not run `npm install` itself so
 * CI controls the dependency tree.
 */

"use strict";

const admin = require("firebase-admin");

async function main() {
  const uid = process.argv[2] || "pinfootball-ci-smoke";

  if (!process.env.GOOGLE_APPLICATION_CREDENTIALS) {
    console.error(
      "ERROR: GOOGLE_APPLICATION_CREDENTIALS must point to a Firebase service account JSON file."
    );
    process.exit(2);
  }

  admin.initializeApp({
    credential: admin.credential.applicationDefault(),
  });

  try {
    const token = await admin.auth().createCustomToken(uid, { ciSmokeUser: true });
    process.stdout.write(token);
  } catch (err) {
    console.error(`ERROR: failed to mint custom token: ${err.message}`);
    process.exit(1);
  }
}

main();
