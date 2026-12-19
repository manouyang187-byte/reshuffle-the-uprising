// =============================================================================
//   PokerKing - PlayFab CloudScript
// =============================================================================
//   Development draft outside the Unity build.
//   The original target was PlayFab Legacy CloudScript.
//   An Azure Functions deployment would require separate handlers.
//
//   Design goals for this draft
//   Keep balance changes and settlement on a trusted server.
//   Validate each request before changing player data.
//   Shared helpers precede the handlers.
// =============================================================================

// ---------------------------- helpers ---------------------------------------

/** Read the caller's virtual currency balance. */
function getBalance(currencyCode) {
    var inv = server.GetUserInventory({ PlayFabId: currentPlayerId });
    return (inv && inv.VirtualCurrency && typeof inv.VirtualCurrency[currencyCode] === "number")
        ? inv.VirtualCurrency[currencyCode] : 0;
}

/** Choose the credit or debit API from the sign of the amount. */
function modifyCurrency(currencyCode, amount) {
    if (!amount) return getBalance(currencyCode);
    if (amount > 0) {
        var add = server.AddUserVirtualCurrency({
            PlayFabId: currentPlayerId,
            VirtualCurrency: currencyCode,
            Amount: amount
        });
        return add.Balance;
    } else {
        var sub = server.SubtractUserVirtualCurrency({
            PlayFabId: currentPlayerId,
            VirtualCurrency: currencyCode,
            Amount: -amount
        });
        return sub.Balance;
    }
}

function readUserData(keys) {
    var r = server.GetUserData({ PlayFabId: currentPlayerId, Keys: keys });
    return r && r.Data ? r.Data : {};
}

function writeUserData(data) {
    server.UpdateUserData({ PlayFabId: currentPlayerId, Data: data });
}

// ---------------------------- handlers --------------------------------------

/**
 * Check the balance and charge the entry fee for a proposed match.
 * Input example { entryFee: 60 }
 * Result { success: bool, balance: int, message?: string }
 */
handlers.tryEnterMatch = function (args, context) {
    var fee = (args && args.entryFee) || 60;
    var balance = getBalance("CH");
    if (balance < fee) {
        return { success: false, balance: balance, message: "INSUFFICIENT_CHIPS" };
    }
    var newBalance = modifyCurrency("CH", -fee);
    return { success: true, balance: newBalance };
};

/**
 * Credit the remaining chips reported by the client.
 * Proposed input { remainingChips: int, matchId: string }
 * A production service must verify the result and reject repeated settlements.
 * The client can otherwise misreport its remaining chips.
 */
handlers.settleMatch = function (args, context) {
    var remaining = parseInt((args && args.remainingChips) || 0, 10);
    if (remaining < 0) throw new Error("INVALID_REMAINING");
    if (remaining > 1000) throw new Error("REMAINING_OUT_OF_RANGE");

    var balance = modifyCurrency("CH", remaining);
    return { balance: balance };
};

/**
 * Award experience and advance levels based on the reported result.
 * Input { won: bool }
 */
handlers.recordMatchResult = function (args, context) {
    var won = !!(args && args.won);
    var data = readUserData(["Exp", "Level"]);
    var exp   = parseInt((data.Exp   && data.Exp.Value)   || "0", 10);
    var level = parseInt((data.Level && data.Level.Value) || "1", 10);

    exp += won ? 30 : 10;
    while (exp >= level * 100) {
        exp  -= level * 100;
        level += 1;
    }
    writeUserData({ Exp: String(exp), Level: String(level) });
    return { exp: exp, level: level };
};

/**
 * Check that the deployed script responds to a client request.
 */
handlers.helloPokerKing = function (args, context) {
    return { ok: true, ts: new Date().getTime(), playerId: currentPlayerId };
};
