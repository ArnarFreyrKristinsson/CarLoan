using CarLoan.Application.Mapping;
using CarLoan.Application.Requests;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LoanRequestMapperTests
{
    [Fact]
    public void ToLoan_ThrowsArgumentOutOfRangeException_WhenCarConditionIsUnsupported()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanRequestMapper.ToLoan(Requests.Create(carCondition: Requests.UnsupportedCarCondition)));
    }

    [Fact]
    public void ToLoan_ThrowsArgumentOutOfRangeException_WhenVehicleCategoryIsUnsupported()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanRequestMapper.ToLoan(Requests.Create(vehicleCategory: Requests.UnsupportedVehicleCategory)));
    }

    [Fact]
    public void ToLoan_ThrowsArgumentOutOfRangeException_WhenCarAgeIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanRequestMapper.ToLoan(Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: -1)));
    }

    [Fact]
    public void ToLoan_ThrowsArgumentOutOfRangeException_WhenUsedCarHasNoAge()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LoanRequestMapper.ToLoan(Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: null)));
    }

    [Fact]
    public void ToLoan_MapsRequestToLoan_WhenLoanRequestProvided()
    {
        var request = Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: 4);

        LoanRequestMapper.ToLoan(request).Should().BeEquivalentTo(
            new Loan(
                new LoanTerms(2_000_000m, 500_000m, 60),
                new Car(CarCondition.Used, VehicleCategory.PetrolOrDiesel, 4)));
    }

    [Fact]
    public void ToLoan_MapsNewCarCondition_WhenNewConditionRequested()
    {
        LoanRequestMapper.ToLoan(Requests.Create(carCondition: RequestedCarCondition.New)).Car.Condition.Should().Be(CarCondition.New);
    }

    [Fact]
    public void ToLoan_MapsNewCarAsAgeZero_WhenNewCarHasNoAge()
    {
        // docs/api-contract.md: a new car may send no age, and no rule reads a new car's age.
        LoanRequestMapper.ToLoan(Requests.Create(carCondition: RequestedCarCondition.New, carAgeInYears: null))
            .Car.Should().Be(new Car(CarCondition.New, VehicleCategory.PetrolOrDiesel, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void ToLoan_MapsNewCarAsAgeZero_WhenNewCarSendsAnAge(int carAgeInYears)
    {
        // A new car's age is never checked, so whatever it sends is not the age the Domain gets.
        LoanRequestMapper.ToLoan(Requests.Create(carCondition: RequestedCarCondition.New, carAgeInYears: carAgeInYears))
            .Car.Should().Be(new Car(CarCondition.New, VehicleCategory.PetrolOrDiesel, 0));
    }

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel, VehicleCategory.PetrolOrDiesel)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid, VehicleCategory.PlugInHybrid)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen, VehicleCategory.ElectricOrHydrogen)]
    public void ToLoan_MapsVehicleCategory_WhenVehicleCategoryRequested(RequestedVehicleCategory requested, VehicleCategory expected)
    {
        LoanRequestMapper.ToLoan(Requests.Create(vehicleCategory: requested)).Car.Category.Should().Be(expected);
    }
}
