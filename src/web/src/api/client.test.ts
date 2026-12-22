import { describe, expect, it } from "vitest";
import { ApiError, errorMessage } from "./client";

describe("errorMessage", () => {
  it.each([
    ["invalidCredentials", "The email or password is incorrect."],
    ["lockedOut", "Too many failed sign-ins. Try again in 5 minutes."],
    ["emailTaken", "An account with this email already exists. Sign in instead."],
    ["registrationClosed", "Registration is closed. Ask an administrator for an account."],
    [
      "noReadableDocuments",
      "You cannot read any document yet. Sign in, or ask an administrator for access.",
    ],
    ["chapterNotFound", "This chapter is not in the library, or you have no access to it."],
  ])("has a short message for %s", (code, message) => {
    expect(errorMessage(new ApiError({ status: 400, title: "Problem", code }))).toBe(message);
  });

  it("falls back to the detail of an unknown problem", () => {
    expect(errorMessage(new ApiError({ status: 500, title: "Error", detail: "Boom." }))).toBe(
      "Boom.",
    );
  });
});
