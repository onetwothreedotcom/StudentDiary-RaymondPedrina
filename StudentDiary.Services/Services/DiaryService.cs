using Microsoft.EntityFrameworkCore;
using StudentDiary.Infrastructure.Data;
using StudentDiary.Infrastructure.Models;
using StudentDiary.Services.DTOs;
using StudentDiary.Services.Interfaces;

namespace StudentDiary.Services.Services
{
    public class DiaryService : IDiaryService
    {
        private readonly StudentDiaryContext _context;

        public DiaryService(StudentDiaryContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<DiaryEntryDto>> GetUserEntriesAsync(int userId)
        {
            try
            {
                var entries = await _context.DiaryEntries
                    .Where(e => e.UserId == userId)
                    .OrderByDescending(e => e.CreatedDate)
                    .Select(e => new DiaryEntryDto
                    {
                        Id = e.Id,
                        Title = e.Title,
                        Content = e.Content,
                        CreatedDate = e.CreatedDate,
                        LastModifiedDate = e.LastModifiedDate,
                        UserId = e.UserId
                    })
                    .ToListAsync();

                return entries;
            }
            catch (Exception)
            {
                return new List<DiaryEntryDto>();
            }
        }

        public async Task<DiaryEntryDto> GetEntryByIdAsync(int entryId, int userId)
        {
            try
            {
                var entry = await _context.DiaryEntries
                    .Where(e => e.Id == entryId && e.UserId == userId)
                    .Select(e => new DiaryEntryDto
                    {
                        Id = e.Id,
                        Title = e.Title,
                        Content = e.Content,
                        CreatedDate = e.CreatedDate,
                        LastModifiedDate = e.LastModifiedDate,
                        UserId = e.UserId
                    })
                    .FirstOrDefaultAsync();

                return entry;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<(bool Success, string Message, DiaryEntryDto Entry)> CreateEntryAsync(int userId, CreateDiaryEntryDto createDto)
        {
            try
            {
                // Verify user exists
                var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
                if (!userExists)
                {
                    return (false, "User not found", null);
                }

                var entry = new DiaryEntry
                {
                    Title = createDto.Title,
                    Content = createDto.Content,
                    CreatedDate = DateTime.UtcNow,
                    LastModifiedDate = DateTime.UtcNow,
                    UserId = userId
                };

                _context.DiaryEntries.Add(entry);
                await _context.SaveChangesAsync();

                var entryDto = new DiaryEntryDto
                {
                    Id = entry.Id,
                    Title = entry.Title,
                    Content = entry.Content,
                    CreatedDate = entry.CreatedDate,
                    LastModifiedDate = entry.LastModifiedDate,
                    UserId = entry.UserId
                };

                return (true, "Diary entry created successfully", entryDto);
            }
            catch (Exception ex)
            {
                return (false, $"Failed to create diary entry: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message, DiaryEntryDto Entry)> UpdateEntryAsync(int userId, UpdateDiaryEntryDto updateDto)
        {
            try
            {
                var entry = await _context.DiaryEntries
                    .Where(e => e.Id == updateDto.Id && e.UserId == userId)
                    .FirstOrDefaultAsync();

                if (entry == null)
                {
                    return (false, "Diary entry not found or access denied", null);
                }

                entry.Title = updateDto.Title;
                entry.Content = updateDto.Content;
                entry.LastModifiedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                var entryDto = new DiaryEntryDto
                {
                    Id = entry.Id,
                    Title = entry.Title,
                    Content = entry.Content,
                    CreatedDate = entry.CreatedDate,
                    LastModifiedDate = entry.LastModifiedDate,
                    UserId = entry.UserId
                };

                return (true, "Diary entry updated successfully", entryDto);
            }
            catch (Exception ex)
            {
                return (false, $"Failed to update diary entry: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteEntryAsync(int entryId, int userId)
        {
            try
            {
                var entry = await _context.DiaryEntries
                    .Where(e => e.Id == entryId && e.UserId == userId)
                    .FirstOrDefaultAsync();

                if (entry == null)
                {
                    return (false, "Diary entry not found or access denied");
                }

                _context.DiaryEntries.Remove(entry);
                await _context.SaveChangesAsync();

                return (true, "Diary entry deleted successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to delete diary entry: {ex.Message}");
            }
        }
    }
}