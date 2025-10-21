using SuperheroManager.Classes; // Use our custom Superhero class
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SuperheroManager
{
    public partial class Form1 : Form
    {
        // Path for our data file. It will be created in the same folder as the .exe
        private readonly string filePath = "superheroes.txt";
        private readonly string summaryPath = "summary.txt";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Load heroes from the file into the grid when the application starts
            RefreshDataGridView();
        }

        #region Core CRUD and UI Logic

        private void btnAdd_Click(object sender, EventArgs e)
        {
            // 1. Validate Input
            if (!ValidateInput(out int age, out int score)) return;

            // 2. Read all existing heroes
            List<Superhero> heroes = ReadAllHeroesFromFile();

            // 3. Create the new hero object
            var hero = new Superhero
            {
                // Generate a new ID. If no heroes exist, start at 1. Otherwise, add 1 to the highest existing ID.
                HeroID = heroes.Any() ? heroes.Max(h => h.HeroID) + 1 : 1,
                Name = txtHeroName.Text,
                Age = age,
                Superpower = txtSuperpower.Text,
                ExamScore = score
            };

            // 4. Calculate Rank and Threat Level
            CalculateRankAndThreat(hero);

            // 5. Add to the list and save back to the file
            heroes.Add(hero);
            WriteAllHeroesToFile(heroes);

            // 6. Update UI
            RefreshDataGridView();
            ClearInputFields();
            MessageBox.Show("Superhero added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            // 1. Make sure a hero is selected
            if (string.IsNullOrWhiteSpace(txtHeroID.Text))
            {
                MessageBox.Show("Please select a hero from the grid to update.", "No Hero Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 2. Validate other inputs
            if (!ValidateInput(out int age, out int score)) return;

            // 3. Read all heroes, find the one to update
            List<Superhero> heroes = ReadAllHeroesFromFile();
            int heroIdToUpdate = int.Parse(txtHeroID.Text);
            Superhero heroToUpdate = heroes.FirstOrDefault(h => h.HeroID == heroIdToUpdate);

            if (heroToUpdate != null)
            {
                // 4. Update its properties
                heroToUpdate.Name = txtHeroName.Text;
                heroToUpdate.Age = age;
                heroToUpdate.Superpower = txtSuperpower.Text;
                heroToUpdate.ExamScore = score;

                // 5. Recalculate Rank and Threat
                CalculateRankAndThreat(heroToUpdate);

                // 6. Save the entire updated list back to the file
                WriteAllHeroesToFile(heroes);

                // 7. Refresh UI
                RefreshDataGridView();
                ClearInputFields();
                MessageBox.Show("Superhero updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            // 1. Make sure a hero is selected
            if (string.IsNullOrWhiteSpace(txtHeroID.Text))
            {
                MessageBox.Show("Please select a hero from the grid to delete.", "No Hero Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 2. Confirm with the user
            var confirmation = MessageBox.Show("Are you sure you want to delete this hero?", "Confirm Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmation == DialogResult.Yes)
            {
                // 3. Read all, remove the selected one, write back
                List<Superhero> heroes = ReadAllHeroesFromFile();
                int heroIdToDelete = int.Parse(txtHeroID.Text);
                heroes.RemoveAll(h => h.HeroID == heroIdToDelete);
                WriteAllHeroesToFile(heroes);

                // 4. Refresh UI
                RefreshDataGridView();
                ClearInputFields();
                MessageBox.Show("Superhero deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnGenerateReport_Click(object sender, EventArgs e)
        {
            List<Superhero> heroes = ReadAllHeroesFromFile();

            if (!heroes.Any())
            {
                MessageBox.Show("No superhero data available to generate a report.", "No Data", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Calculate statistics
            int totalHeroes = heroes.Count;
            double avgAge = heroes.Average(h => h.Age);
            double avgScore = heroes.Average(h => h.ExamScore);

            // Count heroes per rank using LINQ
            int sRankCount = heroes.Count(h => h.Rank == "S-Rank");
            int aRankCount = heroes.Count(h => h.Rank == "A-Rank");
            int bRankCount = heroes.Count(h => h.Rank == "B-Rank");
            int cRankCount = heroes.Count(h => h.Rank == "C-Rank");

            // Display results on labels
            lblTotalHeroes.Text = $"Total Superheroes: {totalHeroes}";
            lblAverageAge.Text = $"Average Age: {avgAge:F2}"; // F2 formats to 2 decimal places
            lblAverageScore.Text = $"Average Score: {avgScore:F2}";
            lblHeroesPerRank.Text = $"Heroes per Rank: S({sRankCount}), A({aRankCount}), B({bRankCount}), C({cRankCount})";

            // Create summary string for the file
            string summaryContent =
                $"{lblTotalHeroes.Text}\n" +
                $"{lblAverageAge.Text}\n" +
                $"{lblAverageScore.Text}\n" +
                $"{lblHeroesPerRank.Text}";

            // Write to summary.txt
            try
            {
                File.WriteAllText(summaryPath, summaryContent);
                MessageBox.Show("Summary report generated and saved to summary.txt", "Report Generated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving summary file: {ex.Message}", "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // When a user clicks on a row in the grid, this event fires
        private void dgvSuperheroes_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // Ensure the click is on a valid row
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvSuperheroes.Rows[e.RowIndex];

                // Populate the textboxes with data from the selected row
                txtHeroID.Text = row.Cells["HeroID"].Value.ToString();
                txtHeroName.Text = row.Cells["Name"].Value.ToString();
                txtAge.Text = row.Cells["Age"].Value.ToString();
                txtSuperpower.Text = row.Cells["Superpower"].Value.ToString();
                txtExamScore.Text = row.Cells["ExamScore"].Value.ToString();
            }
        }

        #endregion

        #region Helper Methods

        // Reads all lines from the text file and converts them into a list of Superhero objects
        private List<Superhero> ReadAllHeroesFromFile()
        {
            var heroes = new List<Superhero>();
            try
            {
                if (File.Exists(filePath))
                {
                    var lines = File.ReadAllLines(filePath);
                    foreach (var line in lines)
                    {
                        var parts = line.Split(',');
                        if (parts.Length == 7) // Ensure the line has the correct number of fields
                        {
                            var hero = new Superhero
                            {
                                HeroID = int.Parse(parts[0]),
                                Name = parts[1],
                                Age = int.Parse(parts[2]),
                                Superpower = parts[3],
                                ExamScore = int.Parse(parts[4]),
                                Rank = parts[5],
                                ThreatLevel = parts[6]
                            };
                            heroes.Add(hero);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reading from file: {ex.Message}", "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return heroes;
        }

        // Takes a list of Superhero objects and writes them to the file, overwriting it
        private void WriteAllHeroesToFile(List<Superhero> heroes)
        {
            try
            {
                // Use LINQ to convert each hero object to its file string format
                var lines = heroes.Select(h => h.ToFileString());
                File.WriteAllLines(filePath, lines);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error writing to file: {ex.Message}", "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // The business logic for calculating rank based on the score
        private void CalculateRankAndThreat(Superhero hero)
        {
            int score = hero.ExamScore;
            if (score >= 81 && score <= 100)
            {
                hero.Rank = "S-Rank";
                hero.ThreatLevel = "Finals Week";
            }
            else if (score >= 61 && score <= 80)
            {
                hero.Rank = "A-Rank";
                hero.ThreatLevel = "Midterm Madness";
            }
            else if (score >= 41 && score <= 60)
            {
                hero.Rank = "B-Rank";
                hero.ThreatLevel = "Group Project Gone Wrong";
            }
            else
            {
                hero.Rank = "C-Rank";
                hero.ThreatLevel = "Pop Quiz";
            }
        }

        // Reloads the data from the file and updates the grid view
        private void RefreshDataGridView()
        {
            List<Superhero> heroes = ReadAllHeroesFromFile();
            dgvSuperheroes.DataSource = null; // Unbind the source first
            dgvSuperheroes.DataSource = heroes; // Re-bind to the new list
        }

        // Clears all input fields
        private void ClearInputFields()
        {
            txtHeroID.Clear();
            txtHeroName.Clear();
            txtAge.Clear();
            txtSuperpower.Clear();
            txtExamScore.Clear();
        }

        // Validates the textboxes to ensure they contain valid data
        private bool ValidateInput(out int age, out int score)
        {
            age = 0;
            score = 0;

            if (string.IsNullOrWhiteSpace(txtHeroName.Text) ||
                string.IsNullOrWhiteSpace(txtAge.Text) ||
                string.IsNullOrWhiteSpace(txtSuperpower.Text) ||
                string.IsNullOrWhiteSpace(txtExamScore.Text))
            {
                MessageBox.Show("All fields must be filled.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (!int.TryParse(txtAge.Text, out age) || age <= 0)
            {
                MessageBox.Show("Age must be a valid positive number.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (!int.TryParse(txtExamScore.Text, out score) || score < 0 || score > 100)
            {
                MessageBox.Show("Exam Score must be a number between 0 and 100.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }

        #endregion
    }
}