using EcoLink.Models;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Branches;
using EcoLink.ViewModels.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EcoLink.Services;

public class BranchService : IBranchService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public BranchService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    // ───────────────────────── Read ─────────────────────────

    public async Task<IReadOnlyList<BranchListItemModel>> GetAllAsync()
    {
        var branches = await _uow.Branches.GetAllAsync();
        var bins = await _uow.Bins.GetAllAsync();
        var wallets = await _uow.Wallets.GetAllAsync();
        var binsPerBranch = bins
            .GroupBy(b => b.BranchId)
            .ToDictionary(g => g.Key, g => g.Count());
        var balancePerBranch = wallets
        .ToDictionary(w => w.BranchId, w => w.Balance);
        return branches
            .OrderBy(b => b.Name)
            .Select(b => new BranchListItemModel
            {
                Id = b.Id,
                Name = b.Name,
                Address = b.Address,
                BinsCount = binsPerBranch.GetValueOrDefault(b.Id),
                Balance = balancePerBranch.TryGetValue(b.Id, out var balance)?balance:null
            })
            .ToList();
    }

    public async Task<BranchFormModel?> GetForEditAsync(int id)
    {
        var branch = await _uow.Branches.GetByIdAsync(id);
        if (branch is null)
            return null;

        return new BranchFormModel
        {
            Name = branch.Name,
            Address = branch.Address
        };
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> CreateAsync(BranchFormModel model)
    {
        var name = model.Name.Trim();

        if (await _uow.Branches.AnyAsync(b => b.Name == name))
            return ServiceResult.Fail("A branch with this name already exists.");

        var branch = new Branch
        {
            Name = name,
            Address = model.Address?.Trim(),
            Wallet = new Wallet { Balance = 0 }
        };

        await _uow.Branches.AddAsync(branch);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, BranchFormModel model)
    {
        var branch = await _uow.Branches.GetByIdAsync(id);
        if (branch is null)
            return ServiceResult.Fail("Branch not found.");

        var name = model.Name.Trim();

        if (await _uow.Branches.AnyAsync(b => b.Name == name && b.Id != id))
            return ServiceResult.Fail("Another branch already uses this name.");

        branch.Name = name;
        branch.Address = model.Address?.Trim();

        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var branch = await _uow.Branches.GetByIdAsync(id);
        if (branch is null)
            return ServiceResult.Fail("Branch not found.");

        if (await _uow.Bins.AnyAsync(b => b.BranchId == id))
            return ServiceResult.Fail("Cannot delete a branch that still has bins.");

        if (await _userManager.Users.AnyAsync(u => u.BranchId == id))
            return ServiceResult.Fail("Cannot delete a branch that still has employees.");

        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == id)).FirstOrDefault();
        if (wallet is not null)
            _uow.Wallets.Remove(wallet);

        _uow.Branches.Remove(branch);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<LookupItemModel>> GetLookupAsync()
    {
        var branches = await _uow.Branches.GetAllAsync();

        return branches
            .OrderBy(b => b.Name)
            .Select(b => new LookupItemModel { Id = b.Id, Name = b.Name })
            .ToList();
    }

}

