export const money = (
    value: number,
    currency: string,
    signed = false,
    digits = 2,
) =>
    new Intl.NumberFormat("en-US", {
        style: "currency",
        currency,
        minimumFractionDigits: digits,
        maximumFractionDigits: digits,
        signDisplay: signed ? "exceptZero" : "auto",
    }).format(value);

export const percent = (value: number, signed = false) =>
    new Intl.NumberFormat("en-US", {
        style: "percent",
        minimumFractionDigits: signed ? 2 : 1,
        maximumFractionDigits: signed ? 2 : 1,
        signDisplay: signed ? "exceptZero" : "auto",
    }).format(value);
