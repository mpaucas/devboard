import { tokenStorage } from "../auth/tokenStorage";

const auth = {
  accessToken: "access-token",
  refreshToken: "refresh-token",
  user: { id: "1", email: "demo@devboard.local", displayName: "Demo" },
};

describe("tokenStorage", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("saves and restores the session", () => {
    tokenStorage.save(auth);

    expect(tokenStorage.getAccess()).toBe(auth.accessToken);
    expect(tokenStorage.getRefresh()).toBe(auth.refreshToken);
    expect(tokenStorage.getUser()).toEqual(auth.user);
  });

  it("clears the session", () => {
    tokenStorage.save(auth);
    tokenStorage.clear();

    expect(tokenStorage.getAccess()).toBeNull();
    expect(tokenStorage.getRefresh()).toBeNull();
    expect(tokenStorage.getUser()).toBeNull();
  });
});
