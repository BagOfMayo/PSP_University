using System.Globalization;
using Pricing.Domain.Discounts;
using Pricing.Domain.Errors;
using Pricing.Domain.Models;

namespace Pricing.Domain;

public class PricingEngine
{
    private readonly List<IDiscountRule> _rules;

    public PricingEngine(List<IDiscountRule> rules)
    {
        _rules = SortByPriority(rules);
    }

    public PricingResult Calculate(PricingInput input)
    {
        if (input.Lines == null || input.Lines.Count == 0)
        {
            throw new PricingException(ErrorCodes.EmptyLines, "Sąskaitoje turi būti bent viena paslaugos eilutė.");
        }

        PricingResult result = new PricingResult();
        
        int totalBilledMinutes = 0;
        decimal subtotal = 0m;

        foreach (PricingLine line in input.Lines)
        {
            int billedMinutes = TimeRounding.RoundUpToBillingUnit(line.Minutes);
            decimal hours = billedMinutes / 60m;
            decimal amount = hours * line.HourlyRate;

            amount = Money.Round2(amount);
            
            LineResult lineResult = new LineResult();
            lineResult.ServiceCode = line.ServiceCode;
            lineResult.Minutes = line.Minutes;
            lineResult.BilledMinutes = billedMinutes;
            lineResult.HourlyRate = line.HourlyRate;
            lineResult.Amount = amount;
            result.Lines.Add(lineResult);

            totalBilledMinutes += billedMinutes;
            subtotal += amount;
        }

        result.Subtotal = subtotal;
        result.TotalBilledHours = totalBilledMinutes / 60m;
        
        ApplyDiscounts(input, result);
        ApplyDiscountCap(result, input.Settings.MaxDiscountRate);
        decimal totalDiscount = SumDiscounts(result);
        
        result.Net = result.Subtotal - totalDiscount;
        result.Vat = Money.Round2(result.Net * input.Settings.VatRate);
        result.Total = result.Net + result.Vat;

        return result;
    }
    
    private void ApplyDiscounts(PricingInput input, PricingResult result)
    {
        List<string> finishedGroups = new List<string>();

        foreach (IDiscountRule rule in _rules)
        {
            decimal amountSoFar = result.Subtotal - SumDiscounts(result);
            DiscountContext context = new DiscountContext(input, result.Subtotal, result.TotalBilledHours, amountSoFar);

            if (rule.Group == DiscountGroups.None)
            {
                AppliedDiscount? discount = rule.Evaluate(context);
                if (discount != null)
                {
                    result.Discounts.Add(discount);
                }
                continue;
            }

            if (finishedGroups.Contains(rule.Group))
            {
                continue;
            }

            finishedGroups.Add(rule.Group);
            ApplyBestInGroup(rule.Group, context, result);
        }
    }
    
    private void ApplyBestInGroup(string group, DiscountContext context, PricingResult result)
    {
        List<AppliedDiscount> candidates = new List<AppliedDiscount>();

        foreach (IDiscountRule rule in _rules)
        {
            if (rule.Group != group)
            {
                continue;
            }

            AppliedDiscount? candidate = rule.Evaluate(context);
            if (candidate != null)
            {
                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        AppliedDiscount best = candidates[0];
        for (int i = 1; i < candidates.Count; i++)
        {
            if (candidates[i].Amount > best.Amount)
            {
                best = candidates[i];
            }
        }

        result.Discounts.Add(best);

        foreach (AppliedDiscount candidate in candidates)
        {
            if (candidate == best)
            {
                continue;
            }

            SkippedDiscount skipped = new SkippedDiscount();
            skipped.Rule = candidate.Rule;
            if (candidate.Amount < best.Amount)
            {
                skipped.Reason = "nesuderinama su " + best.Rule + "; mažesnė nauda ("
                    + FormatAmount(candidate.Amount) + " < " + FormatAmount(best.Amount) + ")";
            }
            else
            {
                skipped.Reason = "nesuderinama su " + best.Rule + "; vienoda nauda, pirmenybė " + best.Rule;
            }
            result.NotApplied.Add(skipped);
        }
    }
    
    private static void ApplyDiscountCap(PricingResult result, decimal maxDiscountRate)
    {
        decimal cap = Money.Round2(result.Subtotal * maxDiscountRate);
        decimal excess = SumDiscounts(result) - cap;

        for (int i = result.Discounts.Count - 1; i >= 0 && excess > 0; i--)
        {
            AppliedDiscount discount = result.Discounts[i];

            decimal reduction = discount.Amount;
            if (excess < reduction)
            {
                reduction = excess;
            }

            discount.Amount = discount.Amount - reduction;
            discount.Note = discount.Note + "; apribota bendros nuolaidos ribos";
            excess = excess - reduction;
        }
    }

    private static decimal SumDiscounts(PricingResult result)
    {
        decimal total = 0m;
        foreach (AppliedDiscount discount in result.Discounts)
        {
            total += discount.Amount;
        }
        return total;
    }
    
    private static List<IDiscountRule> SortByPriority(List<IDiscountRule> rules)
    {
        List<IDiscountRule> sorted = new List<IDiscountRule>();

        foreach (IDiscountRule rule in rules)
        {
            int position = sorted.Count;
            for (int i = 0; i < sorted.Count; i++)
            {
                if (rule.Priority < sorted[i].Priority)
                {
                    position = i;
                    break;
                }
            }
            sorted.Insert(position, rule);
        }

        return sorted;
    }

    private static string FormatAmount(decimal amount)
    {
        return amount.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
