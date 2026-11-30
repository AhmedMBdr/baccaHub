using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement
{
    public class CategoryService : ICategoryService
    {
        private readonly EcommerceDbContext _context;

        public CategoryService(EcommerceDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .AsNoTracking()
                .OrderBy(category => category.CategoryName)
                .Select(category => new CategoryDto
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Descripation = category.Descripation
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<CategoryDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(category => category.CategoryId == id)
                .Select(category => new CategoryDto
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Descripation = category.Descripation
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<OperationResult> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default)
        {
            var categoryName = dto.CategoryName.Trim();
            var description = dto.Descripation?.Trim();
            if (string.IsNullOrWhiteSpace(categoryName) || string.IsNullOrWhiteSpace(description))
            {
                return new OperationResult(false, "اسم التصنيف والوصف مطلوبان.");
            }

            if (await _context.Categories.AnyAsync(category => category.CategoryName.ToUpper() == categoryName.ToUpper(), cancellationToken))
            {
                return new OperationResult(false, "اسم التصنيف مستخدم بالفعل.");
            }

            _context.Categories.Add(new Category
            {
                CategoryName = categoryName,
                Descripation = description
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UpdateAsync(int id, CategoryDto dto, CancellationToken cancellationToken = default)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(item => item.CategoryId == id, cancellationToken);
            if (category is null)
            {
                return new OperationResult(false, "التصنيف غير موجود.");
            }

            var categoryName = dto.CategoryName.Trim();
            var description = dto.Descripation?.Trim();
            if (string.IsNullOrWhiteSpace(categoryName) || string.IsNullOrWhiteSpace(description))
            {
                return new OperationResult(false, "اسم التصنيف والوصف مطلوبان.");
            }

            if (await _context.Categories.AnyAsync(item => item.CategoryId != id && item.CategoryName.ToUpper() == categoryName.ToUpper(), cancellationToken))
            {
                return new OperationResult(false, "اسم التصنيف مستخدم بالفعل.");
            }

            category.CategoryName = categoryName;
            category.Descripation = description;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(item => item.CategoryId == id, cancellationToken);
            if (category is null)
            {
                return new OperationResult(false, "التصنيف غير موجود.");
            }

            if (await _context.Courses.AnyAsync(course => course.CategoryId == id, cancellationToken))
            {
                return new OperationResult(false, "لا يمكن حذف تصنيف مرتبط بكورس.");
            }

            _context.Categories.Remove(category);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException)
            {
                return new OperationResult(false, "لا يمكن حذف تصنيف مرتبط بكورس.");
            }
        }
    }
}
