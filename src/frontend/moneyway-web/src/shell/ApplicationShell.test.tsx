import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import mark from "./assets/moneyway-mark.svg";

afterEach(() => {
    history.replaceState(null, "", "/");
    localStorage.removeItem("moneyway:appearance:v1");
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
});

function openShell(hash = "#overview") {
    history.replaceState(null, "", "/" + hash);
    render(<App />);
}

describe("MoneyWay application shell", () => {
    it("applies the saved density when navigating from Settings to Operations", async () => {
        const user = userEvent.setup();
        openShell("#settings");
        await user.selectOptions(
            screen.getByLabelText("Interface density"),
            "compact",
        );
        await user.click(screen.getByRole("link", { name: "Operations" }));
        const journal = await screen.findByRole("heading", {
            name: "Operations Journal",
        });
        expect(
            journal
                .closest(".mw-shell")
                ?.getAttribute("data-presentation-density"),
        ).toBe("compact");
    });

    it("routes unsupported operation details within Operations and returns focus to the Journal", async () => {
        openShell("#operations/bad%2Fid");
        const user = userEvent.setup();
        const operations = screen.getByRole("link", { name: "Operations" });
        expect(operations.getAttribute("aria-current")).toBe("location");
        expect(
            screen.getByText("The operation identifier is malformed."),
        ).toBeTruthy();
        const back = screen.getByRole("link", { name: "Back to Operations" });
        back.focus();
        await user.keyboard("{Enter}");
        const journal = await screen.findByRole("heading", {
            name: "Operations Journal",
        });
        expect(document.activeElement).toBe(journal);
        expect(operations.getAttribute("aria-current")).toBe("page");
    });

    it("renders the local brand, four primary destinations and observation mode in the Strategy Library", () => {
        const fetch = vi.fn(() => new Promise<Response>(() => undefined));
        vi.stubGlobal("fetch", fetch);
        openShell("#strategies");

        const brand = screen.getByRole("link", { name: "MoneyWay Overview" });
        expect(brand.getAttribute("href")).toBe("#overview");
        expect(brand.querySelector("img")?.getAttribute("src")).toBe(mark);
        expect(brand.textContent).toBe("MoneyWay");

        const nav = screen.getByRole("navigation", { name: "Primary" });
        const links = within(nav).getAllByRole("link");
        expect(links.map((link) => link.textContent)).toEqual([
            "Overview",
            "Market",
            "Operations",
            "Strategies",
        ]);
        expect(links.map((link) => link.getAttribute("aria-current"))).toEqual([
            null,
            null,
            null,
            "page",
        ]);
        expect(
            screen.getByRole("button", { name: "Demo — Observation" }),
        ).toBeTruthy();
        expect(fetch).toHaveBeenCalledWith(
            expect.stringContaining("/api/strategy-definitions"),
            expect.any(Object),
        );
    });

    it("reaches pending pages by keyboard, focuses their heading and marks the active page", async () => {
        const user = userEvent.setup();
        vi.stubGlobal(
            "fetch",
            vi.fn(() => new Promise<Response>(() => undefined)),
        );
        openShell();

        screen.getByText("Skip to content").focus();
        await user.keyboard("{Enter}");
        expect(document.activeElement).toBe(
            screen.getByRole("heading", { name: "Overview" }),
        );
        expect(location.hash).toBe("#overview");

        const market = screen.getByRole("link", { name: "Market" });
        market.focus();
        await user.keyboard("{Enter}");
        const heading = await screen.findByRole("heading", {
            name: "Nasdaq · US100",
        });
        expect(document.activeElement).toBe(heading);
        expect(market.getAttribute("aria-current")).toBe("page");
        expect(
            screen.getByText("Closed OHLC unavailable for this receipt."),
        ).toBeTruthy();
        expect(
            screen.getByRole("link", { name: "Historical workspace" }),
        ).toBeTruthy();
    });

    it("opens the environment dialog and navigates to System Monitor", async () => {
        const user = userEvent.setup();
        openShell("#strategies");
        // jsdom does not implement the native modal methods.
        const element = document.querySelector("dialog")!;
        const showModal = vi.fn(() => element.setAttribute("open", ""));
        const close = vi.fn(() => element.removeAttribute("open"));
        Object.assign(element, { showModal, close });

        const trigger = screen.getByRole("button", {
            name: "Demo — Observation",
        });
        expect(trigger.getAttribute("aria-haspopup")).toBe("dialog");
        trigger.focus();
        await user.keyboard("{Enter}");
        expect(showModal).toHaveBeenCalledOnce();
        const dialog = screen.getByRole("dialog", {
            name: "Demo — Observation",
        });
        const environment = within(dialog).getByRole("navigation", {
            name: "Environment tools",
        });
        expect(
            within(environment)
                .getByRole("link", { name: "Settings" })
                .getAttribute("href"),
        ).toBe("#settings");
        await user.click(
            within(environment).getByRole("link", { name: "System Monitor" }),
        );
        expect(close).toHaveBeenCalledOnce();
        expect(
            await screen.findByRole("heading", { name: "System Monitor" }),
        ).toBe(document.activeElement);
        expect(
            screen.getByText("Overall system status").nextElementSibling
                ?.textContent,
        ).toBe("Unavailable");
        expect(screen.queryByRole("dialog")).toBeNull();
    });

    it("preserves the observation link and reaches the existing unavailable state", async () => {
        const fetch = vi.fn(async () => new Response(null, { status: 404 }));
        vi.stubGlobal("fetch", fetch);
        const user = userEvent.setup();
        openShell("#operations");
        await user.click(
            screen.getByRole("link", { name: "Open Demo results" }),
        );

        expect(location.hash).toBe("#nasdaq-conditional-demo");
        expect(
            await screen.findByText("No hay un informe publicado."),
        ).toBeTruthy();
        expect(fetch).toHaveBeenCalledWith(
            expect.stringMatching(/\/api\/nasdaq\/conditional-demo$/),
            expect.objectContaining({ cache: "no-store" }),
        );
        expect(screen.getByText("Open MoneyWay UI")).toBeTruthy();
    });
});
