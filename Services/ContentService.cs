namespace PetCare.Services;

public static class ArticleCategories
{
    public static readonly string[] All = { "Health", "Nutrition", "Grooming", "Training", "Behavior", "Adoption" };
}

public class ContentService : IContentService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ContentService(ApplicationDbContext db, IAuditService audit) { _db = db; _audit = audit; }

    public async Task<PagedResult<CareArticle>> SearchAsync(string? q, string? category, PetSpecies? species, bool publishedOnly, int page, int pageSize)
    {
        page = Math.Max(1, page);
        var query = _db.CareArticles.AsNoTracking().AsQueryable();
        if (publishedOnly) query = query.Where(a => a.IsPublished);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(a => a.Title.Contains(s) || a.Summary.Contains(s) || a.Content.Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(a => a.Category == category);
        if (species.HasValue) query = query.Where(a => a.TargetSpecies == species.Value || a.TargetSpecies == null);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(a => a.CreatedAtUtc).ThenBy(a => a.Title)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<CareArticle> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public Task<CareArticle?> GetBySlugAsync(string slug, bool publishedOnly) =>
        _db.CareArticles.AsNoTracking().FirstOrDefaultAsync(a => a.Slug == slug && (!publishedOnly || a.IsPublished));

    public Task<CareArticle?> GetByIdAsync(int id) => _db.CareArticles.FirstOrDefaultAsync(a => a.Id == id);

    public Task<List<CareArticle>> LatestAsync(int take) =>
        _db.CareArticles.AsNoTracking().Where(a => a.IsPublished).OrderByDescending(a => a.CreatedAtUtc).ThenBy(a => a.Title).Take(take).ToListAsync();

    /// <summary>Articles that match the species of the owner's pets (or are for every pet), newest first.</summary>
    public async Task<List<CareArticle>> PersonalizedForOwnerAsync(string ownerId, int take)
    {
        var species = await _db.Pets.Where(p => p.OwnerId == ownerId && !p.IsDeleted).Select(p => p.Species).Distinct().ToListAsync();
        var q = _db.CareArticles.AsNoTracking().Where(a => a.IsPublished);
        if (species.Count > 0)
            q = q.Where(a => a.TargetSpecies == null || species.Contains(a.TargetSpecies.Value));
        // Species-specific articles first, then general ones.
        return await q.OrderBy(a => a.TargetSpecies == null ? 1 : 0).ThenByDescending(a => a.CreatedAtUtc).Take(take).ToListAsync();
    }

    public async Task<ServiceResult> SaveAsync(string adminId, ArticleFormViewModel vm)
    {
        if (!ArticleCategories.All.Contains(vm.Category)) return ServiceResult.Fail("Choose a valid category.");

        CareArticle article;
        if (vm.Id == 0)
        {
            article = new CareArticle { AuthorId = adminId, Slug = await UniqueSlugAsync(vm.Title, 0) };
            _db.CareArticles.Add(article);
        }
        else
        {
            var existing = await _db.CareArticles.FirstOrDefaultAsync(a => a.Id == vm.Id);
            if (existing == null) return ServiceResult.Fail("Article not found.");
            article = existing;
            article.UpdatedAtUtc = DateTime.UtcNow;
        }
        article.Title = vm.Title.Trim(); article.Summary = vm.Summary.Trim(); article.Content = vm.Content.Trim();
        article.Category = vm.Category; article.TargetSpecies = vm.TargetSpecies; article.IsPublished = vm.IsPublished;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(adminId, vm.Id == 0 ? "Article created" : "Article updated", nameof(CareArticle), article.Id.ToString(), article.Title);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string adminId, int id)
    {
        var a = await _db.CareArticles.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return ServiceResult.Fail("Article not found.");
        _db.CareArticles.Remove(a);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(adminId, "Article deleted", nameof(CareArticle), id.ToString(), a.Title);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> TogglePublishAsync(string adminId, int id)
    {
        var a = await _db.CareArticles.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return ServiceResult.Fail("Article not found.");
        a.IsPublished = !a.IsPublished; a.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _audit.LogAsync(adminId, a.IsPublished ? "Article published" : "Article unpublished", nameof(CareArticle), id.ToString(), a.Title);
        return ServiceResult.Ok();
    }

    private async Task<string> UniqueSlugAsync(string title, int excludeId)
    {
        var baseSlug = UiHelpers.Slugify(title);
        if (baseSlug.Length > 170) baseSlug = baseSlug[..170];
        var slug = baseSlug; int i = 2;
        while (await _db.CareArticles.AnyAsync(a => a.Slug == slug && a.Id != excludeId)) slug = $"{baseSlug}-{i++}";
        return slug;
    }
}
