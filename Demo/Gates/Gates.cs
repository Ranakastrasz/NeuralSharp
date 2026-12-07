using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Demo.Gates
{
    internal class Gates
    {

        internal static GateTest[] GetTests(int size)
        {
            GateTest[] gateTests = new[]
            {
                new GateTest("BUFFER", 1, inputs => CalculateBUFFER(inputs[0]),
                    BuildLayers(1, 1,size,size)),

                new GateTest("NOT", 1, inputs => CalculateNOT(inputs[0]),
                    BuildLayers(1, 1,size,size)),

                new GateTest("AND", 2, inputs => CalculateAND(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),

                new GateTest("OR", 2, inputs => CalculateOR(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),

                new GateTest("NAND", 2, inputs => CalculateNAND(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),

                new GateTest("NOR", 2, inputs => CalculateNOR(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),

                new GateTest("XOR", 2, inputs => CalculateXOR(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),

                new GateTest("XNOR", 2, inputs => CalculateXNOR(inputs[0], inputs[1]),
                    BuildLayers(2, 1,size,size)),
            };
            return gateTests;
        }

        internal static GateTest[] GetTest(string name, int size)
        {
            GateTest[] tests = GetTests(size);

            if(tests.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                return tests.Where(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
            }
            else
            {
                throw new ArgumentException($"Gate test '{name}' not found.");
            }

        }
        private static List<(float[] Inputs, float[] Expected)> CreateTruthTable(GateTest gateTest)
        {
            List<(float[] Inputs, float[] Expected)> values = new List<(float[] Inputs, float[] Expected)>();
            int combinations = 1 << gateTest.InputCount;

            for(int combination = 0; combination < combinations; combination++)
            {
                float[] inputs = new float[gateTest.InputCount];

                for(int inputIndex = 0; inputIndex < gateTest.InputCount; inputIndex++)
                {
                    int bitPosition = gateTest.InputCount - inputIndex - 1;
                    inputs[inputIndex] = (combination & (1 << bitPosition)) == 0 ? 0f : 1f;
                }

                values.Add((inputs, new[] { gateTest.Calculate(inputs) }));
            }

            return values;
        }

        public sealed record GateTest
        {
            public string Name;
            public int InputCount;
            public Func<float[], float> Calculate;
            public int[] LayerSizes;
            public List<(float[] Inputs, float[] Expected)> TruthTables;
            public GateTest (
                string name,
                int inputCount,
                Func<float[], float> calculate,
                int[] layerSizes)
            {
                Name = name;
                InputCount = inputCount;
                Calculate = calculate;
                LayerSizes = layerSizes;
                TruthTables = CreateTruthTable(this);
            }
        }



        public static int[] BuildLayers(int inputCount, int outputCount, params int[] hiddenSizes)
        {
            return new[] { inputCount }.Concat(hiddenSizes).Append(outputCount).ToArray();
        }

        public static void Output(string name, float[] input, float[] expected, float[] actual)
        {
            var formattedInput = string.Join(", ", input.Select(f => f.ToString("0.0000")));
            var expectedOutput = string.Join(", ", expected.Select(f => f.ToString("0.0000")));
            var actualOutput = string.Join(", ", actual.Select(f => f.ToString("0.0000")));
            float error = expected.Zip(actual, (e, a) => Math.Abs(e - a)).Sum();
            var outputBuilder = new StringBuilder();
            outputBuilder.Append("Input: \t").Append(name).Append("(").Append(formattedInput).AppendLine(") ");
            outputBuilder.Append("Expected: \t'").Append(expectedOutput).AppendLine("' ");
            outputBuilder.Append("Actual: \t'").Append(actualOutput).AppendLine("' ");
            outputBuilder.AppendLine($"Error: \t'{error}' ");
            outputBuilder.AppendLine("----------------------------------------");
            Console.WriteLine(outputBuilder.ToString());
        }

        #region Calculations
        private static float CalculateBUFFER(float a)
        {
            return (float)Math.Round(a);
        }
        private static float CalculateNOT(float a)
        {
            return 1f - (float)Math.Round(a);
        }
        private static float CalculateAND(float a, float b)
        {
            return (float)Math.Round(a) * (float)Math.Round(b);
        }
        private static float CalculateOR(float a, float b)
        {
            return Math.Max((float)Math.Round(a), (float)Math.Round(b));
        }
        private static float CalculateNAND(float a, float b)
        {
            return 1f - ((float)Math.Round(a) * (float)Math.Round(b));
        }
        private static float CalculateNOR(float a, float b)
        {
            return 1f - Math.Max((float)Math.Round(a), (float)Math.Round(b));
        }
        private static float CalculateXOR(float a, float b)
        {
            return Math.Abs((float)Math.Round(a) - (float)Math.Round(b));
        }
        private static float CalculateXNOR(float a, float b)
        {
            return 1f - Math.Abs((float)Math.Round(a) - (float)Math.Round(b));
        }
        #endregion

        public class FloatOutputComparer: IEqualityComparer<float>
        {
            float _tolerance;
            public FloatOutputComparer(float tolerance = 0.1f)
            {
                _tolerance = tolerance;
            }
            public bool Equals(float x, float y)
            {
                return Math.Abs(x - y) < _tolerance;
            }

            public int GetHashCode(float obj)
            {
                return obj.GetHashCode();
            }
        }
    }
}
